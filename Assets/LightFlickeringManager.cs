using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LightFlickeringManager : MonoBehaviour
{
    [SerializeField] private List<Light> lights;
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
    private Coroutine dimmingCoroutine;
    private Coroutine flickeringCoroutine;

    public List<Light> Lights => lights;
    public float FlickeringTime => Random.Range(minFlickeringTime, maxFlickeringTime);
    public float FlickerInterval => flickerInterval;

    private void Start()
    {
        foreach (var light in lights)
        {
            baseIntensities[light] = light.intensity;
        }
    }

    public IEnumerator StartDimmingPhase()
    {
        if (dimmingCoroutine != null)
        {
            StopCoroutine(dimmingCoroutine);
        }
        dimmingCoroutine = StartCoroutine(DimmingPhase());
        yield return dimmingCoroutine;
    }

    public IEnumerator DimmingPhase()
    {
        Debug.Log("Starting dimming phase");
        float dimmingTimer = Random.Range(minDimmingTime, maxDimmingTime);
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
                // Debug.Log($"Dimming light: {light.name}, Target: {targetIntensity}");
            }
            yield return null;
        }

        // Lerp back to original intensity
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
            yield return null;
        }
    }

    public IEnumerator StartFlickeringPhase()
    {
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
        float flickeringTimer = Random.Range(minFlickeringTime, maxFlickeringTime);

        while (flickeringTimer > 0)
        {
            float currentFlickerInterval = GetRandomFlickerInterval();
            flickeringTimer -= currentFlickerInterval;

            foreach (var light in lights)
            {
                light.intensity = (light.intensity > 0) ? 0f : baseIntensities[light];
                // Debug.Log($"{(light.intensity > 0 ? "Flickering light on" : "Flickering light off")}: {light.name}");
            }

            yield return new WaitForSeconds(currentFlickerInterval);
        }

        ShutOffLights();
    }

    private void ShutOffLights()
    {
        foreach (var light in lights)
        {
            Debug.Log($"Shutting off light: {light.name}");
            light.intensity = 0f;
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
