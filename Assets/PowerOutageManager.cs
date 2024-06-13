using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

public class PowerOutageEventManager : MonoBehaviour
{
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

    private Collider generatorCollider;
    private Collider lightswitchCollider;
    private Canvas generatorCanvas;
    private Canvas lightswitchCanvas;
    private bool isPowerOutageActive = false;
    private AutoExposure autoExposure;
    private float originalAutoExposureMin;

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

        // Ensure player light is initially off
        if (playerLight != null)
        {
            playerLight.enabled = false;
        }
    }

    public void StartPowerOutageEvent()
    {
        if (isPowerOutageActive) return;

        isPowerOutageActive = true;
        TurnOffLightsAndEmissiveObjects();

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

        // Enable player's dim light
        if (playerLight != null)
        {
            playerLight.enabled = true;
        }
    }

    private void TurnOffLightsAndEmissiveObjects()
    {
        foreach (var light in lights)
        {
            light.enabled = false;
        }

        foreach (var emissiveObject in emissiveObjects)
        {
            emissiveObject.SetActive(false);
        }
    }

    private void TurnOnLightsAndEmissiveObjects()
    {
        foreach (var light in lights)
        {
            light.enabled = true;
        }

        foreach (var emissiveObject in emissiveObjects)
        {
            emissiveObject.SetActive(true);
        }
    }

    private void OnGeneratorTaskComplete()
    {
        // Disable generator collider after interaction
        generatorCollider.enabled = false;

        // Activate lightswitch collider for interaction
        lightswitchCollider.enabled = true;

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

        // Deactivate lightswitch canvas
        if (lightswitchCanvas != null) lightswitchCanvas.gameObject.SetActive(false);

        TurnOnLightsAndEmissiveObjects();
        isPowerOutageActive = false;

        // Reset auto exposure level if post processing is enabled
        if (autoExposure != null)
        {
            autoExposure.minLuminance.value = originalAutoExposureMin;
        }

        // Disable player's dim light
        if (playerLight != null)
        {
            playerLight.enabled = false;
        }

        // Notify the GameManager that the event is complete
        if (gameManager != null)
        {
            gameManager.OnPowerOutageEventComplete();
        }
    }
}
