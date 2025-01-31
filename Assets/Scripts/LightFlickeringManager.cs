using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LightFlickeringManager : MonoBehaviour
{
    [SerializeField] private List<Light> lights;
    [SerializeField] private List<GameObject> emissiveObjects; // List of game objects with emissive materials
    [SerializeField] private float minIntensityPercentage = 0.5f; // percentage change for minimum intensity
    [SerializeField] private float maxIntensityPercentage = 0.5f; // percentage change for maximum intensity
    [SerializeField] private float flickerInterval = 0.1f; // base interval between flicks
    [SerializeField] private float flickerIntervalMinOffset = 0.05f; // minimum offset for randomizing flicker interval
    [SerializeField] private float flickerIntervalMaxOffset = 0.2f; // maximum offset for randomizing flicker interval
    [SerializeField] private float dimmingLoopDuration = 1f; // base duration for each dimming and brightening cycle
    [SerializeField] private float dimmingLoopDurationMinOffset = 0.2f; // minimum offset for randomizing dimming loop duration
    [SerializeField] private float dimmingLoopDurationMaxOffset = 0.5f; // maximum offset for randomizing dimming loop duration
    [SerializeField] private float minDimmingTime = 3f; // minimum total time for the dimming phase
    [SerializeField] private float maxDimmingTime = 7f; // maximum total time for the dimming phase
    [SerializeField] private float minFlickeringTime = 3f; // minimum total time for the flickering phase
    [SerializeField] private float maxFlickeringTime = 7f; // maximum total time for the flickering phase

    private Dictionary<Light, float> baseIntensities = new Dictionary<Light, float>();
    private Dictionary<Renderer, Color> originalEmissiveColors = new Dictionary<Renderer, Color>();
    private Coroutine dimmingCoroutine;
    private Coroutine flickeringCoroutine;
    public AudioSource switchAudioSource; // Reference to the AudioSource
    public SwitchRotator switchRotator; // Reference to the SwitchRotator script

    public List<Light> Lights => lights;
    public float FlickeringTime => Random.Range(minFlickeringTime, maxFlickeringTime);
    public float FlickerInterval => flickerInterval;
    public AudioSource dimmingAudioSource;

    [SerializeField] private EEJumpscareManager jumpscareManager; // Reference to the EEJumpscareManager
    [SerializeField] private float nosferatuSpawnChance = 0.5f; // Chance to spawn Nosferatu during flickering phase
    private bool nosferatuSpawnedDuringFlicker = false;
    private bool hasNosferatuEventOccurred = false; // Ensures the EE only happens once per game

    public GameManager gameManager;

    private void Start()
    {
        foreach (var light in lights)
        {
            baseIntensities[light] = light.intensity;
        }

        foreach (var emissiveObject in emissiveObjects)
        {
            Renderer renderer = emissiveObject.GetComponent<Renderer>();
            if (renderer != null && renderer.material.HasProperty("_EmissionColor"))
            {
                originalEmissiveColors[renderer] = renderer.material.GetColor("_EmissionColor");
            }
        }
    }

    public IEnumerator StartDimmingPhase(bool isPowerEventRunning = false)
    {
        if (dimmingCoroutine != null)
        {
            StopCoroutine(dimmingCoroutine);
        }
        dimmingCoroutine = StartCoroutine(DimmingPhase(isPowerEventRunning));
        yield return dimmingCoroutine;
    }

    public IEnumerator DimmingPhase(bool isPowerEventRunning = false)
    {
        Debug.Log("Starting dimming phase");

        // Play the dimming buzz sound
        AudioManager.Instance.PlaySFXFromSource("sfx_dimmingbuzz", dimmingAudioSource,1.0f, loop: true);

        float dimmingTimer = Random.Range(minDimmingTime, maxDimmingTime);
        Debug.Log($"isPowerEventRunning: {isPowerEventRunning}");
        if(isPowerEventRunning)
            dimmingTimer -= 1f;

        bool isDimmingUp = false; // start with dimming down
        float dimmingCycleTimer = GetRandomDimmingLoopDuration();

        while (dimmingTimer > 0)
        {
            dimmingTimer -= Time.deltaTime;
            dimmingCycleTimer -= Time.deltaTime;

            if (dimmingCycleTimer <= 0)
            {
                // switch between dimming down and brightening up
                isDimmingUp = !isDimmingUp;
                dimmingCycleTimer = GetRandomDimmingLoopDuration();
            }

            foreach (var light in lights)
            {
                float minIntensity = baseIntensities[light] * (1 - minIntensityPercentage);
                float maxIntensity = baseIntensities[light] * (1 + maxIntensityPercentage);
                float targetIntensity = isDimmingUp ? maxIntensity : minIntensity;
                light.intensity = Mathf.Lerp(light.intensity, targetIntensity, Time.deltaTime / dimmingLoopDuration);
            }

            foreach (var renderer in originalEmissiveColors.Keys)
            {
                Color originalColor = originalEmissiveColors[renderer];
                Color targetEmissionColor = isDimmingUp ? originalColor : Color.black;
                renderer.material.SetColor("_EmissionColor", Color.Lerp(renderer.material.GetColor("_EmissionColor"), targetEmissionColor, Time.deltaTime / dimmingLoopDuration));
                renderer.material.EnableKeyword("_EMISSION");
            }

            yield return null;
        }

        float startVolume = dimmingAudioSource.volume;
        float timeElapsed = 0f;
        float fadeDuration = 1f;

        while (timeElapsed < fadeDuration)
        {
            // Lerp volume from the starting value down to 0
            dimmingAudioSource.volume = Mathf.Lerp(startVolume, 0f, timeElapsed / fadeDuration);

            timeElapsed += Time.deltaTime;
            yield return null;
        }

        // Set to 0 explicitly at the end
        dimmingAudioSource.volume = 0f;
        AudioManager.Instance.StopSFXLoop(dimmingAudioSource);

        if(isPowerEventRunning)
            yield break;

        bool allLightsRestored = false;
        while (!allLightsRestored)
        {
            allLightsRestored = true;
            foreach (var light in lights)
            {
                light.intensity = Mathf.Lerp(light.intensity, baseIntensities[light], Time.deltaTime / dimmingLoopDuration);
                if (Mathf.Abs(light.intensity - baseIntensities[light]) > 0.01f)
                {
                    allLightsRestored = false;
                }
            }

            foreach (var renderer in originalEmissiveColors.Keys)
            {
                renderer.material.SetColor("_EmissionColor", Color.Lerp(renderer.material.GetColor("_EmissionColor"), originalEmissiveColors[renderer], Time.deltaTime / dimmingLoopDuration));
                renderer.material.EnableKeyword("_EMISSION");
            }

            yield return null;
        }


    }

    public void RestoreLights()
    {
        StartCoroutine(RestoreLightsCoro());
    }

    public IEnumerator RestoreLightsCoro()
    {
                bool allLightsRestored = false;
        while (!allLightsRestored)
        {
            allLightsRestored = true;
            foreach (var light in lights)
            {
                light.intensity = Mathf.Lerp(light.intensity, baseIntensities[light], Time.deltaTime / dimmingLoopDuration);
                if (Mathf.Abs(light.intensity - baseIntensities[light]) > 0.01f)
                {
                    allLightsRestored = false;
                }
            }

            foreach (var renderer in originalEmissiveColors.Keys)
            {
                renderer.material.SetColor("_EmissionColor", Color.Lerp(renderer.material.GetColor("_EmissionColor"), originalEmissiveColors[renderer], Time.deltaTime / dimmingLoopDuration));
                renderer.material.EnableKeyword("_EMISSION");
            }

            yield return null;
        }
    }

    public void BeginFlickeringPhase()
    {
        StartCoroutine(StartFlickeringPhase());
    }

    public IEnumerator StartFlickeringPhase()
    {
        AudioManager.Instance.StopSFXLoop(dimmingAudioSource);
        if (dimmingCoroutine != null)
        {
            StopCoroutine(dimmingCoroutine);
            dimmingCoroutine = null;
        }

        if (flickeringCoroutine != null)
        {
            StopCoroutine(flickeringCoroutine);
        }
        flickeringCoroutine = StartCoroutine(FlickeringPhase());
        yield return flickeringCoroutine;
    }

    public IEnumerator FlickeringPhase()
    {
        Debug.Log("Starting flickering phase");

        if(gameManager.isEventRunning)
        {
            Debug.Log("PowerOutage Event Running");
            yield break;
        }

        if (!hasNosferatuEventOccurred && !nosferatuSpawnedDuringFlicker && Random.value < nosferatuSpawnChance)
        {
            jumpscareManager.SpawnNosferatu();
            nosferatuSpawnedDuringFlicker = true;
            hasNosferatuEventOccurred = true; // Mark that the event has occurred
        }


        float flickeringTimer = Random.Range(minFlickeringTime, maxFlickeringTime);

        while (flickeringTimer > 0)
        {
            float currentFlickerInterval = GetRandomFlickerInterval();
            flickeringTimer -= currentFlickerInterval;

            bool isLightOn = lights[0].intensity > 0; // Check the state of the first light to determine the current state
            if (isLightOn)
            {
                // Turn off lights and emissive objects
                foreach (var light in lights)
                {
                    light.intensity = 0f;
                }

                foreach (var renderer in originalEmissiveColors.Keys)
                {
                    renderer.material.SetColor("_EmissionColor", Color.black);
                    renderer.material.EnableKeyword("_EMISSION");
                }

                if (switchRotator != null)
                {
                    switchRotator.ToggleSwitch();
                }
            }
            else
            {
                // Turn on lights and emissive objects
                foreach (var light in lights)
                {
                    light.intensity = baseIntensities[light];
                }

                foreach (var renderer in originalEmissiveColors.Keys)
                {
                    renderer.material.SetColor("_EmissionColor", originalEmissiveColors[renderer]);
                    renderer.material.EnableKeyword("_EMISSION");
                }

                if (switchRotator != null)
                {
                    switchRotator.ToggleSwitch();
                }
            }

            // Play the switch sound effect
            PlayRandomFlickSound();

            yield return new WaitForSeconds(currentFlickerInterval);
        }

        // Ensure everything is restored after the flickering phase
        foreach (var light in lights)
        {
            light.intensity = baseIntensities[light];
        }

        foreach (var renderer in originalEmissiveColors.Keys)
        {
            renderer.material.SetColor("_EmissionColor", originalEmissiveColors[renderer]);
            renderer.material.EnableKeyword("_EMISSION");
        }

        if (nosferatuSpawnedDuringFlicker)
        {
            jumpscareManager.TriggerNosferatuFadeOut();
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

    private void ShutOffLights()
    {
        foreach (var light in lights)
        {
            Debug.Log($"Shutting off light: {light.name}");
            light.intensity = 0f;
        }

        foreach (var renderer in originalEmissiveColors.Keys)
        {
            renderer.material.SetColor("_EmissionColor", Color.black);
        }
    }

    private void RestoreEmissiveObjects()
    {
        foreach (var kvp in originalEmissiveColors)
        {
            kvp.Key.material.SetColor("_EmissionColor", kvp.Value);
        }
    }

    private float GetRandomDimmingLoopDuration()
    {
        float randomOffset = Random.Range(dimmingLoopDurationMinOffset, dimmingLoopDurationMaxOffset);
        return dimmingLoopDuration + (Random.value > 0.5f ? randomOffset : -randomOffset);
    }

    private float GetRandomFlickerInterval()
    {
        float randomOffset = Random.Range(flickerIntervalMinOffset, flickerIntervalMaxOffset);
        return flickerInterval + (Random.value > 0.5f ? randomOffset : -randomOffset);
    }
}

