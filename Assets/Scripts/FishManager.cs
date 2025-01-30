using System.Collections;
using UnityEngine;
using EZCameraShake; // Ensure you have the EZ Camera Shake plugin imported

public class FishManager : MonoBehaviour
{
    [Header("Fish Settings")]
    [Tooltip("Assign the Fish GameObject that should be activated.")]
    public GameObject fishGameObject;

    [Header("Activation Settings")]
    [Tooltip("Optional delay before activating the fish.")]
    public float activationDelay = 0f;

    [Tooltip("AudioSource to play jump scare sounds.")]
    public AudioSource audioSource;

    [Header("Camera Shake Settings")]
    [Tooltip("Reference to the specific CameraShaker instance you want to use for the fish jump scare.")]
    public CameraShaker targetCameraShaker; // Assign via Inspector

    [Tooltip("Magnitude for the camera shake.")]
    public float shakeMagnitude = 10f;

    [Tooltip("Roughness for the camera shake.")]
    public float shakeRoughness = 20f;

    [Tooltip("Time to fade in the shake effect.")]
    public float shakeFadeInTime = 0.05f;

    [Tooltip("Time over which the shake fades out.")]
    public float shakeFadeOutTime = 0.1f;

    // Key used in PlayerPrefs to track if the first playthrough has occurred
    private const string FirstPlaythroughKey = "FishFirstPlaythroughCompleted";

    private bool hasTriggered = false;
    private CameraShakeInstance shakeInstance;

    private void Start()
    {
        // Ensure the fish GameObject is initially inactive
        if (fishGameObject != null && fishGameObject.activeSelf)
        {
            fishGameObject.SetActive(false);
        }

        // Validate references
        if (fishGameObject == null)
        {
            Debug.LogError("Fish GameObject is not assigned in the FishManager.");
        }

        if (audioSource == null)
        {
            Debug.LogError("AudioSource is not assigned in the FishManager.");
        }

        if (targetCameraShaker == null)
        {
            Debug.LogError("CameraShaker is not assigned in the FishManager. Please assign the CameraShaker instance.");
        }
        else
        {
            targetCameraShaker.enabled = false; // Disable initially
        }

        //ResetFirstPlaythrough();

    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered)
            return; // Prevent multiple triggers in the same playthrough

        if (other.CompareTag("Player"))
        {
            hasTriggered = true; // Ensure this block runs only once per playthrough

            bool isFirstPlaythrough = !PlayerPrefs.HasKey(FirstPlaythroughKey);

            if (isFirstPlaythrough)
            {
                // Always activate the fish on the first playthrough
                Debug.Log("First playthrough detected. Activating fish.");
                ActivateFish();

                // Mark the first playthrough as completed
                PlayerPrefs.SetInt(FirstPlaythroughKey, 1);
                PlayerPrefs.Save(); // Ensure the data is saved
            }
            else
            {
                // 30% chance to activate the fish on subsequent playthroughs
                float chance = Random.Range(0f, 1f);
                Debug.Log($"Subsequent playthrough detected. Chance rolled: {chance * 100}%");

                if (chance <= 0.3f)
                {
                    Debug.Log("30% chance succeeded. Activating fish.");
                    ActivateFish();
                }
                else
                {
                    Debug.Log("30% chance failed. Fish not activated.");
                }
            }
        }
    }

    /// <summary>
    /// Activates the fish GameObject and plays the jump scare sound with camera shake.
    /// </summary>
    private void ActivateFish()
    {
        if (fishGameObject != null)
        {
            fishGameObject.SetActive(true);
            Debug.Log("Fish GameObject activated.");
        }

        if (audioSource != null)
        {
            StartCoroutine(ActivateSoundWithDelay(0.3f));
        }
    }

    /// <summary>
    /// Coroutine to play the jump scare sound after a specified delay.
    /// </summary>
    /// <param name="delay">Time in seconds to wait before playing the sound.</param>
    /// <returns>IEnumerator for coroutine.</returns>
    private IEnumerator ActivateSoundWithDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        audioSource.Play();
        Debug.Log("Jump scare sound played.");
        yield return new WaitForSeconds(0.1f);
                // Start the camera shake
        if (targetCameraShaker != null)
        {
            targetCameraShaker.enabled = true; // Enable the CameraShaker

            // Start the shake with specified parameters
            shakeInstance = targetCameraShaker.StartShake(shakeMagnitude, shakeRoughness, shakeFadeInTime);
            Debug.Log("Camera shake started.");

            // Optionally, you can start a coroutine to fade out the shake after a certain duration
            StartCoroutine(FadeOutShakeAfterDelay(shakeFadeOutTime));
        }
    }

    /// <summary>
    /// Coroutine to fade out the camera shake after a specified delay.
    /// </summary>
    /// <param name="delay">Time in seconds to wait before starting the fade out.</param>
    /// <returns>IEnumerator for coroutine.</returns>
    private IEnumerator FadeOutShakeAfterDelay(float delay)
    {
        // Wait for the delay before starting to fade out
        yield return new WaitForSeconds(delay);

        if (shakeInstance != null)
        {
            shakeInstance.StartFadeOut(shakeFadeOutTime);
            Debug.Log("Camera shake fade out started.");
        }

        // Optionally, disable the CameraShaker after fade out
        yield return new WaitForSeconds(shakeFadeOutTime);
        if (targetCameraShaker != null)
        {
            targetCameraShaker.enabled = false;
            Debug.Log("CameraShaker disabled after fade out.");
        }
    }

    /// <summary>
    /// Resets the first playthrough flag. Use this method if you want to allow the first playthrough behavior again.
    /// For example, call this method when the player fully restarts the game.
    /// </summary>
    public void ResetFirstPlaythrough()
    {
        if (PlayerPrefs.HasKey(FirstPlaythroughKey))
        {
            PlayerPrefs.DeleteKey(FirstPlaythroughKey);
            Debug.Log("First playthrough flag reset.");
        }

        hasTriggered = false; // Allow triggering again
    }
}
