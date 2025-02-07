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

    /// <summary>
    /// Once the scare actually succeeds, we set this to true so it never triggers again in this playthrough.
    /// </summary>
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

        // Uncomment for testing multiple times in one session:
        // ResetFirstPlaythrough();
    }

    private void OnTriggerEnter(Collider other)
    {
        // We only care about the Player
        if (!other.CompareTag("Player"))
            return;

        // If we have already succeeded once, do nothing more this playthrough
        if (hasTriggered)
        {
            Debug.Log("Fish scare already triggered this playthrough; ignoring.");
            return;
        }

        bool isFirstPlaythrough = !PlayerPrefs.HasKey(FirstPlaythroughKey);

        if (isFirstPlaythrough)
        {
            // 100% chance first time
            Debug.Log("First playthrough detected. Activating fish jumpscare now.");
            TriggerFish();
            
            // Mark the first playthrough as completed
            PlayerPrefs.SetInt(FirstPlaythroughKey, 1);
            PlayerPrefs.Save();
        }
        else
        {
            // For subsequent playthroughs, keep trying 30% chance each time we enter
            float chance = Random.Range(0f, 1f);
            Debug.Log($"Subsequent playthrough. 30% chance. Rolled {chance * 100:F1}%");

            if (chance <= 0.25f)
            {
                Debug.Log("Roll succeeded => Triggering fish jumpscare.");
                TriggerFish();
            }
            else
            {
                Debug.Log("Roll failed => Not triggering fish. Player can try again if they re-enter the trigger.");
            }
        }
    }

    /// <summary>
    /// Activates the fish & ensures it won't trigger again this playthrough.
    /// </summary>
    private void TriggerFish()
    {
        hasTriggered = true; // Mark that it's done for this playthrough

        if (fishGameObject != null)
        {
            fishGameObject.SetActive(true);
            fishGameObject.GetComponent<FishNavigator>().enabled = true;
            Debug.Log("Fish GameObject activated.");
        }

        // You can do an optional delay if needed:
        if (audioSource != null)
        {
            StartCoroutine(ActivateSoundWithDelay(0.3f));
        }
    }

    private IEnumerator ActivateSoundWithDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        audioSource.Play();
        Debug.Log("Jump scare sound played.");

        // Small wait before camera shake starts
        yield return new WaitForSeconds(0.1f);

        if (targetCameraShaker != null)
        {
            targetCameraShaker.enabled = true;
            shakeInstance = targetCameraShaker.StartShake(shakeMagnitude, shakeRoughness, shakeFadeInTime);
            Debug.Log("Camera shake started.");
            StartCoroutine(FadeOutShakeAfterDelay(shakeFadeOutTime));
        }
    }

    private IEnumerator FadeOutShakeAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (shakeInstance != null)
        {
            shakeInstance.StartFadeOut(shakeFadeOutTime);
            Debug.Log("Camera shake fade out started.");
        }

        yield return new WaitForSeconds(shakeFadeOutTime);

        if (targetCameraShaker != null)
        {
            targetCameraShaker.enabled = false;
            Debug.Log("CameraShaker disabled after fade out.");
        }
    }

    /// <summary>
    /// Resets the first playthrough flag. For testing or if you want to re-run the event.
    /// </summary>
    public void ResetFirstPlaythrough()
    {
        if (PlayerPrefs.HasKey(FirstPlaythroughKey))
        {
            PlayerPrefs.DeleteKey(FirstPlaythroughKey);
            Debug.Log("First playthrough flag reset.");
        }

        hasTriggered = false; // Allow triggering again in the same session
    }
}
