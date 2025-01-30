using System.Collections;
using UnityEngine;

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

    // Key used in PlayerPrefs to track if the first playthrough has occurred
    private const string FirstPlaythroughKey = "FishFirstPlaythroughCompleted";

    private bool hasTriggered = false;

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
                // 20% chance to activate the fish on subsequent playthroughs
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
    /// Activates the fish GameObject and plays the jump scare sound.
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
