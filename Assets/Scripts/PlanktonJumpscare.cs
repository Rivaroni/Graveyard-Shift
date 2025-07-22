using System.Collections;
using UnityEngine;
using EZCameraShake;

public class PlanktonJumpscare : MonoBehaviour
{
    public GameObject planktonPrefab;
    public BoxCollider jumpscareTrigger;

    [Header("Camera Shake Settings")]
    [Tooltip("Reference to the specific CameraShaker instance you want to use.")]
    public CameraShaker targetCameraShaker; // Assign via Inspector
    public float shakeMagnitude = 10f;
    public float shakeRoughness = 20f;
    public float shakeFadeInTime = 0.05f;
    public float shakeFadeOutTime = 0.1f;

    private CameraShakeInstance shakeInstance;

    // Key used in PlayerPrefs to track whether the first playthrough has triggered this jumpscare
    private const string FirstPlaythroughKey = "PlanktonJumpscare_FirstPlaythroughCompleted";

    private void Start()
    {
        // Ensure plankton is initially inactive
        if (planktonPrefab != null)
        {
            planktonPrefab.SetActive(false);
        }

        // Disable the CameraShaker if you want it off initially
        if (targetCameraShaker != null)
        {
            targetCameraShaker.enabled = false;
        }

        // Initially disable the trigger; we'll enable it when we're ready to use it
        jumpscareTrigger.enabled = false;
    }

    /// <summary>
    /// Call this method from anywhere to "arm" the jumpscare trigger. 
    /// When the player next enters, the script checks if we should spawn plankton.
    /// </summary>
    public void TriggerJumpscare()
    {
        jumpscareTrigger.enabled = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        Debug.Log("Player entered the jumpscare trigger.");

        // Check if it's the very first playthrough or not
        bool isFirstPlaythrough = !PlayerPrefs.HasKey(FirstPlaythroughKey);

        if (isFirstPlaythrough)
        {
            // 100% spawn
            Debug.Log("First playthrough => Guaranteed plankton jump scare.");
            SpawnPlankton();

            // Mark the first playthrough as completed
            PlayerPrefs.SetInt(FirstPlaythroughKey, 1);
            PlayerPrefs.Save();
        }
        else
        {
            // 45% chance
            float chance = Random.Range(0f, 1f);
            Debug.Log($"Subsequent playthrough => 45% chance. Rolled: {chance:F2}");

            if (chance <= .45f)
            {
                Debug.Log("45% roll succeeded => spawning plankton jump scare.");
                SpawnPlankton();
            }
            else
            {
                Debug.Log("45% roll failed => no plankton spawn this time.");
            }
        }

        // Disable the trigger so we don't repeatedly spawn
        jumpscareTrigger.enabled = false;
    }

    void SpawnPlankton()
    {
        if (planktonPrefab != null)
        {
            planktonPrefab.SetActive(true);
            planktonPrefab.GetComponent<FishNavigator>().enabled = true;
            Debug.Log("[PlanktonJumpscare] Plankton has been spawned/enabled!");
        }

        // Trigger the camera shake
        PlayCameraShake();

        // Play the plankton SFX
        AudioManager.Instance.PlaySFX("sfx_planktonpower", 1.0f);
    }

    private void PlayCameraShake()
    {
        if (targetCameraShaker == null)
        {
            Debug.LogWarning("[PlanktonJumpscare] No CameraShaker assigned. Skipping shake.");
            return;
        }

        targetCameraShaker.enabled = true;

        shakeInstance = targetCameraShaker.StartShake(shakeMagnitude, shakeRoughness, shakeFadeInTime);
        Debug.Log("[PlanktonJumpscare] Camera shake started.");

        StartCoroutine(FadeOutShakeAfterDelay(shakeFadeOutTime));
    }

    private IEnumerator FadeOutShakeAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (shakeInstance != null)
        {
            shakeInstance.StartFadeOut(shakeFadeOutTime);
            Debug.Log("[PlanktonJumpscare] Camera shake fade-out started.");
        }

        yield return new WaitForSeconds(shakeFadeOutTime);

        if (targetCameraShaker != null)
        {
            targetCameraShaker.enabled = false;
            Debug.Log("[PlanktonJumpscare] CameraShaker disabled after fade out.");
        }
    }

    /// <summary>
    /// Optional method if you ever want to reset the first-playthrough status (e.g. for testing).
    /// </summary>
    public void ResetFirstPlaythrough()
    {
        if (PlayerPrefs.HasKey(FirstPlaythroughKey))
        {
            PlayerPrefs.DeleteKey(FirstPlaythroughKey);
            PlayerPrefs.Save();
            Debug.Log("[PlanktonJumpscare] First playthrough flag reset.");
        }
    }
}
