using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LightFlickeringManager : MonoBehaviour
{
    [SerializeField] private List<Light> lights;
    [SerializeField] private float minIntensityPercentage = 0.5f; // percentage change for minimum intensity
    [SerializeField] private float maxIntensityPercentage = 0.5f; // percentage change for maximum intensity
    [SerializeField] private float flickerInterval = 0.1f; // base interval between flicks
    [SerializeField] private float flickerIntervalOffset = 0.05f; // offset for randomizing flicker interval
    [SerializeField] private float dimmingLoopDuration = 1f; // base duration for each dimming and brightening cycle
    [SerializeField] private float dimmingLoopDurationOffset = 0.5f; // offset for randomizing dimming loop duration
    [SerializeField] private float dimmingTime = 5f; // total time for the dimming phase
    [SerializeField] private float flickeringTime = 5f; // total time for the flickering phase

    private Dictionary<Light, float> baseIntensities = new Dictionary<Light, float>();
    private float dimmingTimer;
    private bool isDimming;
    private bool isDimmingUp; // to track if we are dimming down or up
    private float dimmingCycleTimer;

    private void Start()
    {
        foreach (var light in lights)
        {
            baseIntensities[light] = light.intensity;
        }
        StartCoroutine(DimmingPhase());
    }

    private IEnumerator DimmingPhase()
    {
        isDimming = true;
        isDimmingUp = false; // start with dimming down
        dimmingTimer = dimmingTime;
        dimmingCycleTimer = GetRandomDimmingLoopDuration();
        Debug.Log("Starting dimming phase");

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

        StartCoroutine(FlickeringPhase());
    }

    private IEnumerator FlickeringPhase()
    {
        float flickeringTimer = flickeringTime;
        Debug.Log("Starting flickering phase");

        while (flickeringTimer > 0)
        {
            flickeringTimer -= flickerInterval;

            foreach (var light in lights)
            {
                light.intensity = (light.intensity > 0) ? 0f : baseIntensities[light];
                // Debug.Log($"{(light.intensity > 0 ? "Flickering light on" : "Flickering light off")}: {light.name}");
            }

            yield return new WaitForSeconds(GetRandomFlickerInterval());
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
        return dimmingLoopDuration + Random.Range(-dimmingLoopDurationOffset, dimmingLoopDurationOffset);
    }

    private float GetRandomFlickerInterval()
    {
        return flickerInterval + Random.Range(-flickerIntervalOffset, flickerIntervalOffset);
    }
}
