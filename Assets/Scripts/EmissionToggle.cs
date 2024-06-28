using System.Collections;
using UnityEngine;

public class EmissionToggle : MonoBehaviour
{
    public Material openMaterial; // Material for "OPEN"
    public Material foreverMaterial; // Material for "FOREVER"
    public float minEmissionIntensity = -10.0f; // Minimum emission intensity
    public float delay = 1.0f; // Delay between toggles
    public float lerpRate = 1.0f; // Rate at which the emission intensity lerps
    public Light targetLight; // The light to toggle on and off
    public float audioVolume = 1.0f; // Volume for the light buzz sound effect
    public float minPitch = 0.9f; // Minimum pitch for the sound effect
    public float maxPitch = 1.1f; // Maximum pitch for the sound effect

    public float openLightRange = 20f; // Range for the "OPEN" light
    public float foreverLightRange = 30f; // Range for the "FOREVER" light

    private Color openInitialEmissionColor = new Color(54 / 255f, 191 / 255f, 1 / 255f);
    private Color foreverInitialEmissionColor = new Color(191 / 255f, 14 / 255f, 118 / 255f);
    private float openInitialEmissionIntensity = 1.58f; // Default max intensity for OPEN
    private float foreverInitialEmissionIntensity = 2.38f; // Default max intensity for FOREVER
    private float lightInitialIntensity = 1.85f; // Default max intensity for the light

    private Coroutine openCoroutine;
    private Coroutine foreverCoroutine;
    private Coroutine bothCoroutine;

    private AudioSource audioSource; // AudioSource for light buzz sound effect

    void Start()
    {
        if (openMaterial != null && foreverMaterial != null && targetLight != null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }
            SetInitialEmission(openMaterial, openInitialEmissionColor, minEmissionIntensity);
            SetInitialEmission(foreverMaterial, foreverInitialEmissionColor, minEmissionIntensity);
            lightInitialIntensity = targetLight.intensity;
            targetLight.intensity = 0f;
            StartEmissionLoop();
        }
    }

    public void StartEmissionLoop()
    {
        if (openCoroutine != null) StopCoroutine(openCoroutine);
        if (foreverCoroutine != null) StopCoroutine(foreverCoroutine);
        if (bothCoroutine != null) StopCoroutine(bothCoroutine);
        bothCoroutine = StartCoroutine(ToggleEmission());
    }

    public void StopEmissionLoop()
    {
        if (openCoroutine != null) StopCoroutine(openCoroutine);
        if (foreverCoroutine != null) StopCoroutine(foreverCoroutine);
        if (bothCoroutine != null) StopCoroutine(bothCoroutine);

        // Turn off emissions immediately when stopping the loop
        SetInitialEmission(openMaterial, openInitialEmissionColor, minEmissionIntensity);
        SetInitialEmission(foreverMaterial, foreverInitialEmissionColor, minEmissionIntensity);
        targetLight.intensity = 0f;
    }

    private void SetInitialEmission(Material material, Color color, float intensity)
    {
        // Set the emission color based on the intensity without changing the original color
        material.SetColor("_EmissionColor", color * Mathf.Pow(2.0f, intensity));
        material.EnableKeyword("_EMISSION");
    }

    private IEnumerator ToggleEmission()
    {
        while (true)
        {
            // Turn on "OPEN" emission
            if (openCoroutine != null) StopCoroutine(openCoroutine);
            openCoroutine = StartCoroutine(LerpEmissionAndLight(openMaterial, openInitialEmissionColor, openInitialEmissionIntensity, true, openLightRange));
            yield return new WaitForSeconds(delay);

            // Turn off "OPEN" emission
            if (openCoroutine != null) StopCoroutine(openCoroutine);
            openCoroutine = StartCoroutine(LerpEmissionAndLight(openMaterial, openInitialEmissionColor, openInitialEmissionIntensity, false, openLightRange));
            yield return new WaitForSeconds(delay);

            // Turn on "FOREVER" emission and the light
            if (foreverCoroutine != null) StopCoroutine(foreverCoroutine);
            foreverCoroutine = StartCoroutine(LerpEmissionAndLight(foreverMaterial, foreverInitialEmissionColor, foreverInitialEmissionIntensity, true, foreverLightRange));
            yield return new WaitForSeconds(delay);

            // Turn off "FOREVER" emission and the light
            if (foreverCoroutine != null) StopCoroutine(foreverCoroutine);
            foreverCoroutine = StartCoroutine(LerpEmissionAndLight(foreverMaterial, foreverInitialEmissionColor, foreverInitialEmissionIntensity, false, foreverLightRange));
            yield return new WaitForSeconds(delay);

            // Turn on both emissions (using "FOREVER" light settings)
            if (bothCoroutine != null) StopCoroutine(bothCoroutine);
            bothCoroutine = StartCoroutine(LerpBothEmissionsAndLight());
            yield return new WaitForSeconds(delay);

            // Turn off both emissions
            if (openCoroutine != null) StopCoroutine(openCoroutine);
            openCoroutine = StartCoroutine(LerpEmissionAndLight(openMaterial, openInitialEmissionColor, openInitialEmissionIntensity, false, openLightRange));
            if (foreverCoroutine != null) StopCoroutine(foreverCoroutine);
            foreverCoroutine = StartCoroutine(LerpEmissionAndLight(foreverMaterial, foreverInitialEmissionColor, foreverInitialEmissionIntensity, false, foreverLightRange));
            yield return new WaitForSeconds(delay);
        }
    }

    private IEnumerator LerpEmissionAndLight(Material material, Color initialColor, float initialIntensity, bool isOn, float targetRange)
    {
        float elapsedTime = 0f;
        float startEmissionIntensity = isOn ? minEmissionIntensity : initialIntensity;
        float endEmissionIntensity = isOn ? initialIntensity : minEmissionIntensity;
        float startLightIntensity = isOn ? 0f : lightInitialIntensity;
        float endLightIntensity = isOn ? lightInitialIntensity : 0f;

        if (isOn)
        {
            audioSource.loop = true;
            audioSource.pitch = Random.Range(minPitch, maxPitch);
            AudioManager.Instance.PlaySFXFromSource("sfx_lightbuzz", audioSource, audioVolume, audioSource.pitch, true);
        }
        else
        {
            audioSource.Stop();
        }

        while (elapsedTime < lerpRate)
        {
            float newEmissionIntensity = Mathf.Lerp(startEmissionIntensity, endEmissionIntensity, elapsedTime / lerpRate);
            Color newEmissionColor = initialColor * Mathf.Pow(2.0f, newEmissionIntensity);
            material.SetColor("_EmissionColor", newEmissionColor);
            material.EnableKeyword("_EMISSION");

            targetLight.intensity = Mathf.Lerp(startLightIntensity, endLightIntensity, elapsedTime / lerpRate);
            targetLight.color = initialColor;
            targetLight.range = targetRange;

            elapsedTime += Time.deltaTime;
            yield return null;
        }

        Color finalEmissionColor = initialColor * Mathf.Pow(2.0f, endEmissionIntensity);
        material.SetColor("_EmissionColor", finalEmissionColor);
        material.EnableKeyword("_EMISSION");

        targetLight.intensity = endLightIntensity;
        targetLight.range = targetRange;
        targetLight.color = initialColor;
    }

    private IEnumerator LerpBothEmissionsAndLight()
    {
        float elapsedTime = 0f;
        float startOpenEmissionIntensity = minEmissionIntensity;
        float endOpenEmissionIntensity = openInitialEmissionIntensity;
        float startForeverEmissionIntensity = minEmissionIntensity;
        float endForeverEmissionIntensity = foreverInitialEmissionIntensity;
        float startLightIntensity = 0f;
        float endLightIntensity = lightInitialIntensity;

        audioSource.loop = true;
        audioSource.pitch = Random.Range(minPitch, maxPitch);
        AudioManager.Instance.PlaySFXFromSource("sfx_lightbuzz", audioSource, audioVolume, audioSource.pitch, true);

        while (elapsedTime < lerpRate)
        {
            float newOpenEmissionIntensity = Mathf.Lerp(startOpenEmissionIntensity, endOpenEmissionIntensity, elapsedTime / lerpRate);
            Color newOpenEmissionColor = openInitialEmissionColor * Mathf.Pow(2.0f, newOpenEmissionIntensity);
            openMaterial.SetColor("_EmissionColor", newOpenEmissionColor);
            openMaterial.EnableKeyword("_EMISSION");

            float newForeverEmissionIntensity = Mathf.Lerp(startForeverEmissionIntensity, endForeverEmissionIntensity, elapsedTime / lerpRate);
            Color newForeverEmissionColor = foreverInitialEmissionColor * Mathf.Pow(2.0f, newForeverEmissionIntensity);
            foreverMaterial.SetColor("_EmissionColor", newForeverEmissionColor);
            foreverMaterial.EnableKeyword("_EMISSION");

            targetLight.intensity = Mathf.Lerp(startLightIntensity, endLightIntensity, elapsedTime / lerpRate);
            targetLight.color = foreverInitialEmissionColor;
            targetLight.range = foreverLightRange;

            elapsedTime += Time.deltaTime;
            yield return null;
        }

        Color finalOpenEmissionColor = openInitialEmissionColor * Mathf.Pow(2.0f, endOpenEmissionIntensity);
        openMaterial.SetColor("_EmissionColor", finalOpenEmissionColor);
        openMaterial.EnableKeyword("_EMISSION");

        Color finalForeverEmissionColor = foreverInitialEmissionColor * Mathf.Pow(2.0f, endForeverEmissionIntensity);
        foreverMaterial.SetColor("_EmissionColor", finalForeverEmissionColor);
        foreverMaterial.EnableKeyword("_EMISSION");

        targetLight.intensity = endLightIntensity;
        targetLight.range = foreverLightRange;
        targetLight.color = foreverInitialEmissionColor;
    }
}
