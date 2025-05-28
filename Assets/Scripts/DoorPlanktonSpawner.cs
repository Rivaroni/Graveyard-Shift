using UnityEngine;
using EZCameraShake; // For camera shake

public class DoorPlanktonSpawner : MonoBehaviour
{
    [Header("References")]
    public DoorController doorController;
    public GameObject door;
    public GameObject planktonPrefab;

    [Header("Spawn Conditions")]
    public float negativeAngleThreshold = -45f;
    public float positiveAngleThreshold = 90f;
    [Tooltip("If checked, we’ll spawn when the door is above the positive angle threshold; otherwise we spawn below the negative threshold.")]
    public bool usePositiveThreshold = false;  // <-- NEW BOOLEAN

    [Header("Camera Shake Settings")]
    public CameraShaker targetCameraShaker;
    public float shakeMagnitude = 10f;
    public float shakeRoughness = 20f;
    public float shakeFadeInTime = 0.05f;
    public float shakeFadeOutTime = 0.1f;

    private bool hasSpawned = false;
    private bool wasOpen = false;
    private bool hasTriedThisOpen = false;
    private CameraShakeInstance shakeInstance;
    public float spawnRatePercentage = 0.15f;

    private void Start()
    {
        if (planktonPrefab != null)
            planktonPrefab.SetActive(false);

        if (targetCameraShaker != null)
            targetCameraShaker.enabled = false;
    }

    private void Update()
    {
        if (doorController == null || planktonPrefab == null || door == null)
            return;

        bool isOpenNow = doorController.IsOpen;

        // Detect door just opened
        if (!wasOpen && isOpenNow)
        {
//            Debug.Log("[DoorPlanktonSpawner] Door transitioned from closed to open.");
            hasTriedThisOpen = false;
        }
        wasOpen = isOpenNow;

        // 1) Door is open
        // 2) Plankton hasn't spawned before
        // 3) We haven't done the random check this open
        // 4) The last opener can be either the Player or the AI (we allow both)
        if (isOpenNow && !hasSpawned && !hasTriedThisOpen 
            && (doorController.LastOpener == DoorOpener.Player))
        {
            float localY = door.transform.localEulerAngles.y;
            float normalizedY = (localY > 180f) ? localY - 360f : localY;

//            Debug.Log($"[DoorPlanktonSpawner] localY={localY:F2}, normalizedY={normalizedY:F2}, " +
//                      $"negThreshold={negativeAngleThreshold}, posThreshold={positiveAngleThreshold}, " +
//                      $"usePositiveThreshold={usePositiveThreshold}");

            // ---------------------------------------------------------
            // EITHER negative threshold or positive threshold check
            // depending on the 'usePositiveThreshold' boolean.
            // ---------------------------------------------------------
            bool meetsAngleRequirement = false;
            if (usePositiveThreshold)
            {
                // We want to check if the door’s angle is >= some positive threshold
                if (normalizedY >= positiveAngleThreshold)
                {
                    meetsAngleRequirement = true;
                }
            }
            else
            {
                // We want to check if the door’s angle is <= some negative threshold
                if (normalizedY <= negativeAngleThreshold)
                {
                    meetsAngleRequirement = true;
                }
            }

            if (meetsAngleRequirement)
            {
                // If you want a 15% random chance:
                float randomValue = Random.Range(0f, 1f);
                Debug.Log($"[DoorPlanktonSpawner] Checking 15% chance. randomValue={randomValue:F2}");
                if (randomValue <= spawnRatePercentage)
                {
                    Debug.Log("[DoorPlanktonSpawner] 15% chance succeeded, spawning Plankton.");
                    SpawnPlankton();
                    hasSpawned = true;
                }
                else
                {
                    Debug.Log("[DoorPlanktonSpawner] 15% chance failed, no plankton this time.");
                }

                hasTriedThisOpen = true;
            }
            else
            {
//                Debug.Log("[DoorPlanktonSpawner] Door angle not in threshold; no random check yet.");
            }
        }
    }

private void SpawnPlankton()
{
    if (planktonPrefab != null && !planktonPrefab.activeSelf)
    {
        planktonPrefab.SetActive(true);
        planktonPrefab.GetComponent<FishNavigator>().enabled = true;
        Debug.Log("[DoorPlanktonSpawner] Plankton has been spawned/enabled!");
    }

    // Play camera shake as before
    PlayCameraShake();

    // 1) Put your SFX names into an array:
    string[] possibleSFX = 
    {
        "sfx_planktonkrab",
        "sfx_fishjump",
        "sfx_fishjump1",
        "sfx_fishjump2",
        "sfx_planktonpower"
    };

    // 2) Pick a random index from 0 up to (but not including) array length
    int randomIndex = Random.Range(0, possibleSFX.Length);

    // 3) Grab that clip name
    string chosenSFX = possibleSFX[randomIndex];

    // 4) Play it as usual
    AudioManager.Instance.PlaySFX(chosenSFX, 1.0f);
    
    // (Optional) Log which SFX we played
    Debug.Log("[DoorPlanktonSpawner] Playing random SFX: " + chosenSFX);
}


    private void PlayCameraShake()
    {
        if (targetCameraShaker == null)
        {
            Debug.LogWarning("[DoorPlanktonSpawner] No CameraShaker assigned. Skipping shake.");
            return;
        }

        targetCameraShaker.enabled = true;
        shakeInstance = targetCameraShaker.StartShake(shakeMagnitude, shakeRoughness, shakeFadeInTime);
        Debug.Log("[DoorPlanktonSpawner] Camera shake started.");
        StartCoroutine(FadeOutShakeAfterDelay(shakeFadeOutTime));
    }

    private System.Collections.IEnumerator FadeOutShakeAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (shakeInstance != null)
        {
            shakeInstance.StartFadeOut(shakeFadeOutTime);
            Debug.Log("[DoorPlanktonSpawner] Camera shake fade-out started.");
        }

        yield return new WaitForSeconds(shakeFadeOutTime);

        if (targetCameraShaker != null)
        {
            targetCameraShaker.enabled = false;
            Debug.Log("[DoorPlanktonSpawner] CameraShaker disabled after fade out.");
        }
    }
}
