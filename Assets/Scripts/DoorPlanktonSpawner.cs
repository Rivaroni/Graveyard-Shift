using UnityEngine;
using EZCameraShake; // Make sure you have the EZ Camera Shake plugin imported

public class DoorPlanktonSpawner : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Reference to the DoorController script on the same or another GameObject.")]
    public DoorController doorController;

    [Tooltip("Door GameObject whose rotation we check.")]
    public GameObject door;

    [Tooltip("Plankton GameObject or prefab to enable/instantiate.")]
    public GameObject planktonPrefab;

    [Header("Spawn Conditions")]
    [Tooltip("Trigger if normalizedY <= this value (e.g., -45f).")]
    public float negativeAngleThreshold = -45f; 

    [Header("Camera Shake Settings")]
    [Tooltip("Reference to the specific CameraShaker instance you want to use.")]
    public CameraShaker targetCameraShaker; // Assign via Inspector
    public float shakeMagnitude = 10f;
    public float shakeRoughness = 20f;
    public float shakeFadeInTime = 0.05f;
    public float shakeFadeOutTime = 0.1f;

    // Internal flags
    private bool hasSpawned = false;       // Once we spawn plankton, never again
    private bool wasOpen = false;          // Tracks previous door state for "open/closed" transitions
    private bool hasTriedThisOpen = false; // Ensures we only try the random chance once per open

    private CameraShakeInstance shakeInstance;

    private void Start()
    {
        // Ensure the plankton is initially inactive
        if (planktonPrefab != null)
        {
            planktonPrefab.SetActive(false);
        }

        // If you want the shaker disabled at first, do so here:
        if (targetCameraShaker != null)
        {
            targetCameraShaker.enabled = false;
        }
    }

    private void Update()
    {
        // 1) Verify references are assigned
        if (doorController == null)
        {
            Debug.LogWarning("[DoorPlanktonSpawner] DoorController reference is missing!");
            return;
        }
        if (planktonPrefab == null)
        {
            Debug.LogWarning("[DoorPlanktonSpawner] PlanktonPrefab reference is missing!");
            return;
        }
        if (door == null)
        {
            Debug.LogWarning("[DoorPlanktonSpawner] Door GameObject reference is missing!");
            return;
        }

        // 2) Check if door just transitioned from closed to open
        bool isOpenNow = doorController.IsOpen;
        if (!wasOpen && isOpenNow)
        {
            // Door just opened this frame
            Debug.Log("[DoorPlanktonSpawner] Door transitioned from closed to open.");
            hasTriedThisOpen = false;
        }
        wasOpen = isOpenNow;

        // 3) If door is open, the plankton hasn't spawned before,
        //    and we haven't done the random chance check yet this open:
        if (isOpenNow && !hasSpawned && !hasTriedThisOpen)
        {
            // Check the angle to see if the door is opened far enough
            float localY = door.transform.localEulerAngles.y;

            // Normalize from 0..360 into -180..180
            float normalizedY = (localY > 180f) ? localY - 360f : localY;

            Debug.Log($"[DoorPlanktonSpawner] localY={localY:F2}, normalizedY={normalizedY:F2}, negativeAngleThreshold={negativeAngleThreshold}");

            // Only do the random chance if the door has passed the threshold
            if (normalizedY <= negativeAngleThreshold)
            {
                // We'll attempt the 35% chance now
                float randomValue = Random.Range(0f, 1f);
                Debug.Log($"[DoorPlanktonSpawner] Checking 35% chance. randomValue={randomValue:F2}");

                if (randomValue <= 0.35f)
                {
                    // SUCCESS: Spawn plankton
                    Debug.Log("[DoorPlanktonSpawner] 35% chance succeeded, spawning Plankton.");
                    SpawnPlankton();
                    hasSpawned = true; // Once spawned, never spawn again
                }
                else
                {
                    Debug.Log("[DoorPlanktonSpawner] 35% chance failed, no plankton this time.");
                }

                // We have now tried once for this open event
                hasTriedThisOpen = true;
            }
            else
            {
                // If the door hasn't yet reached the threshold,
                // we can log it, but we won't set hasTriedThisOpen = true
                // so that if the door rotates further open in the same open cycle,
                // we can attempt again.
                Debug.Log("[DoorPlanktonSpawner] Door not past angle threshold yet; no random check yet.");
            }
        }
    }

    private void SpawnPlankton()
    {
        if (planktonPrefab != null && !planktonPrefab.activeSelf)
        {
            planktonPrefab.SetActive(true);
            Debug.Log("[DoorPlanktonSpawner] Plankton has been spawned/enabled!");
        }

        // Trigger the camera shake
        PlayCameraShake();

        // Play the plankton SFX
        AudioManager.Instance.PlaySFX("sfx_planktonkrab", 1.0f);
    }

    /// <summary>
    /// Plays the camera shake using EZCameraShake, then fades out.
    /// </summary>
    private void PlayCameraShake()
    {
        // Ensure we have a valid camera shaker reference
        if (targetCameraShaker == null)
        {
            Debug.LogWarning("[DoorPlanktonSpawner] No CameraShaker assigned. Skipping shake.");
            return;
        }

        // Enable the CameraShaker if it's disabled
        targetCameraShaker.enabled = true;

        // Start the camera shake
        shakeInstance = targetCameraShaker.StartShake(shakeMagnitude, shakeRoughness, shakeFadeInTime);
        Debug.Log("[DoorPlanktonSpawner] Camera shake started.");

        // Fade out the shake after the specified duration
        StartCoroutine(FadeOutShakeAfterDelay(shakeFadeOutTime));
    }

    private System.Collections.IEnumerator FadeOutShakeAfterDelay(float delay)
    {
        // Wait for the delay before starting to fade out
        yield return new WaitForSeconds(delay);

        if (shakeInstance != null)
        {
            shakeInstance.StartFadeOut(shakeFadeOutTime);
            Debug.Log("[DoorPlanktonSpawner] Camera shake fade-out started.");
        }

        // Optionally, disable the CameraShaker after fade out
        yield return new WaitForSeconds(shakeFadeOutTime);

        if (targetCameraShaker != null)
        {
            targetCameraShaker.enabled = false;
            Debug.Log("[DoorPlanktonSpawner] CameraShaker disabled after fade out.");
        }
    }
}
