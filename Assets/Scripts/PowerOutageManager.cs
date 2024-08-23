using UnityEngine;
using UnityEngine.Rendering.PostProcessing;
using System.Collections;
using System.Collections.Generic;

public class PowerOutageEventManager : MonoBehaviour
{
    public delegate void PowerOutageEventHandler(bool isOutage);
    public static event PowerOutageEventHandler OnPowerOutage;

    public GameObject generator; // The generator object
    public GameObject lightswitch; // The lightswitch object
    public Light[] lights; // Array of lights in the scene
    public GameObject[] emissiveObjects;
    public TaskInteraction generatorTask; // Reference to the TaskInteraction script on the generator
    public TaskInteraction lightSwitchTask; // Reference to the TaskInteraction script on the lightswitch
    public PostProcessVolume postProcessVolume; // Reference to the PostProcessVolume
    public Light playerLight; // Reference to the player's dim light
    public float autoExposureMinDuringOutage = 2.2f; // Auto exposure level during the outage
    public GameManager gameManager; // Reference to the GameManager
    public float lerpSpeed = 1.0f; // Speed of light intensity lerp

    private Collider generatorCollider;
    private Collider lightswitchCollider;
    private Canvas generatorCanvas;
    private Canvas lightswitchCanvas;
    private bool isPowerOutageActive = false;
    private AutoExposure autoExposure;
    private float originalAutoExposureMin;
    private Dictionary<Renderer, Color> originalEmissiveColors = new Dictionary<Renderer, Color>();
    public EmissionToggle emissionToggle;
    private float originalPlayerLightIntensity;
    public AudioSource generatorAudioSource;
    public AudioSource mainAreaAudioSource;
    public AudioSource switchAudioSource;
    public SwitchRotator switchRotator;
    public QuestManager questManager;

    // Add a reference to the endTrigger
    public GameObject endTrigger;

    private void Start()
    {
        generatorCollider = generator.GetComponent<Collider>();
        lightswitchCollider = lightswitch.GetComponent<Collider>();
        generatorCanvas = generator.GetComponentInChildren<Canvas>();
        lightswitchCanvas = lightswitch.GetComponentInChildren<Canvas>();

        // Deactivate colliders initially
        generatorCollider.enabled = false;
        lightswitchCollider.enabled = false;

        // Deactivate canvases initially
        if (generatorCanvas != null) generatorCanvas.gameObject.SetActive(false);
        if (lightswitchCanvas != null) lightswitchCanvas.gameObject.SetActive(false);

        generatorTask.SetOnCompleteAction(OnGeneratorTaskComplete);
        lightSwitchTask.SetOnCompleteAction(OnLightSwitchTaskComplete);

        // Get the AutoExposure settings if PostProcessVolume is assigned
        if (postProcessVolume != null && postProcessVolume.profile != null)
        {
            postProcessVolume.profile.TryGetSettings(out autoExposure);
            if (autoExposure != null)
            {
                originalAutoExposureMin = autoExposure.minLuminance.value;
            }
        }

        // Store the original intensity of the player light and ensure it is initially off
        if (playerLight != null)
        {
            originalPlayerLightIntensity = playerLight.intensity;
            playerLight.intensity = 0f;
            playerLight.enabled = false;
        }

        if (generatorAudioSource != null)
        {
            AudioManager.Instance.PlaySFXFromSource("sfx_generatoron", generatorAudioSource, 0.8f, loop: true);
        }

        // Store the original emissive intensities
        foreach (var emissiveObject in emissiveObjects)
        {
            Renderer renderer = emissiveObject.GetComponent<Renderer>();
            if (renderer != null && renderer.material.HasProperty("_EmissionColor"))
            {
                originalEmissiveColors[renderer] = renderer.material.GetColor("_EmissionColor");
            }
        }

        CheckEndTriggerState();
    }

    private void Update()
    {
        CheckEndTriggerState();
    }

    private void CheckEndTriggerState()
    {
        if (isPowerOutageActive && endTrigger != null && endTrigger.activeSelf)
        {
            endTrigger.SetActive(false);
            Debug.Log("endTrigger hidden because power outage event is active.");
        }
    }

    public void StartPowerOutageEvent()
    {
        // Prevent starting the power outage event if the endTrigger is active
        if (endTrigger != null && endTrigger.activeSelf)
        {
            Debug.Log("Cannot start power outage event because endTrigger is active.");
            return;
        }

        if (isPowerOutageActive) return;

        isPowerOutageActive = true;
        TurnOffLightsAndDimEmissiveObjects();
        AudioManager.Instance.StopSFXLoop(generatorAudioSource);
        AudioManager.Instance.PlaySFXFromSourcePitch("sfx_powerdown", mainAreaAudioSource, 1.0f);
        AudioManager.Instance.PlayMusic("mus_amb01", 0.3f, false);
        ObjectiveManager.UpdateObjectiveText("Find and restart the generator.", true);

        // Notify listeners that the power outage has started
        OnPowerOutage?.Invoke(true);

        // Activate generator canvas before initializing task
        if (generatorCanvas != null) generatorCanvas.gameObject.SetActive(true);
        generatorTask.InitializeTask();

        // Enable generator collider for interaction
        generatorCollider.enabled = true;
        lightswitchCollider.enabled = false;

        // Change auto exposure level if post processing is enabled
        if (autoExposure != null)
        {
            autoExposure.minLuminance.value = autoExposureMinDuringOutage;
        }

        // Enable and lerp the player's dim light
        if (playerLight != null)
        {
            playerLight.enabled = true;
            StartCoroutine(LerpLightIntensity(playerLight, 0f, originalPlayerLightIntensity));
        }

        if (emissionToggle != null)
        {
            emissionToggle.StopEmissionLoop();
        }

        // Hide the endTrigger if it is active
        if (endTrigger != null && endTrigger.activeSelf)
        {
            endTrigger.SetActive(false);
            Debug.Log("endTrigger hidden because power outage event started.");
        }
    }

    private void TurnOffLightsAndDimEmissiveObjects()
    {
        foreach (var light in lights)
        {
            light.enabled = false;
        }

        foreach (var kvp in originalEmissiveColors)
        {
            kvp.Key.material.SetColor("_EmissionColor", Color.black);
        }
    }

    private void TurnOnLightsAndRestoreEmissiveObjects()
    {
        foreach (var light in lights)
        {
            light.enabled = true;
        }

        foreach (var kvp in originalEmissiveColors)
        {
            kvp.Key.material.SetColor("_EmissionColor", kvp.Value);
        }

        if (emissionToggle != null)
        {
            emissionToggle.StartEmissionLoop();
        }
    }

    private void OnGeneratorTaskComplete()
    {
        // Disable generator collider after interaction
        generatorCollider.enabled = false;

        if (generatorAudioSource != null)
        {
            AudioManager.Instance.PlaySFXFromSource("sfx_generatoron", generatorAudioSource, 0.8f, loop: true);
        }

        // Activate lightswitch collider for interaction
        lightswitchCollider.enabled = true;

        ObjectiveManager.UpdateObjectiveText("Find and flip the light switch.", true);

        // Deactivate generator canvas
        if (generatorCanvas != null) generatorCanvas.gameObject.SetActive(false);
        // Activate lightswitch canvas before initializing task
        if (lightswitchCanvas != null) lightswitchCanvas.gameObject.SetActive(true);
        lightSwitchTask.InitializeTask();
    }

    private void OnLightSwitchTaskComplete()
    {
        // Disable lightswitch collider after interaction
        lightswitchCollider.enabled = false;

        PlayRandomFlickSound();
        switchRotator.ToggleSwitch();

        // Deactivate lightswitch canvas
        if (lightswitchCanvas != null) lightswitchCanvas.gameObject.SetActive(false);

        TurnOnLightsAndRestoreEmissiveObjects();
        isPowerOutageActive = false;

        // Notify listeners that the power outage has ended
        OnPowerOutage?.Invoke(false);

        // Reset auto exposure level if post processing is enabled
        if (autoExposure != null)
        {
            autoExposure.minLuminance.value = originalAutoExposureMin;
        }

        // Lerp the player's dim light intensity back to 0 and then disable it
        if (playerLight != null)
        {
            StartCoroutine(LerpLightIntensity(playerLight, originalPlayerLightIntensity, 0f, () => playerLight.enabled = false));
        }

        if (emissionToggle != null)
        {
            emissionToggle.StartEmissionLoop();
        }

        // Show the endTrigger again if it was hidden and all quests are completed
        if (endTrigger != null && !endTrigger.activeSelf && questManager.allQuestsCompletedButEnd)
        {
            endTrigger.SetActive(true);
            Debug.Log("endTrigger shown because power outage event ended and all quests are completed.");
        }

        // Notify the GameManager that the event is complete
        if (gameManager != null)
        {
            gameManager.OnPowerOutageEventComplete();
        }
    }

    private void PlayRandomFlickSound()
    {
        if (!switchAudioSource.isPlaying)
        {
            int randomIndex = Random.Range(0, 5); // Random index between 0 and 4
            string soundName = $"sfx_lightflick0{randomIndex}"; // Construct the sound name
            AudioManager.Instance.PlaySFXOneShotFromSource(soundName, switchAudioSource, 1f, 1f); // Play the sound
        }
    }

    private IEnumerator LerpLightIntensity(Light light, float startIntensity, float endIntensity, System.Action onComplete = null)
    {
        float elapsedTime = 0f;
        while (elapsedTime < lerpSpeed)
        {
            light.intensity = Mathf.Lerp(startIntensity, endIntensity, elapsedTime / lerpSpeed);
            elapsedTime += Time.deltaTime;
            yield return null;
        }
        light.intensity = endIntensity;
        onComplete?.Invoke();
    }
}
