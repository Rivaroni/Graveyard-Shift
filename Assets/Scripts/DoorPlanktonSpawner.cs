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
    public SlasherManager slasherManager;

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
            Debug.Log("[DoorPlanktonSpawner] Door transitioned from closed to open.");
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

            Debug.Log($"[DoorPlanktonSpawner] localY={localY:F2}, normalizedY={normalizedY:F2}, threshold={negativeAngleThreshold}");

            if (normalizedY <= negativeAngleThreshold)
            {
                float randomValue = Random.Range(0f, 1f);
                Debug.Log($"[DoorPlanktonSpawner] Checking 35% chance. randomValue={randomValue:F2}");

                // 35% chance
                if (randomValue <= 0.15f && (slasherManager.CurrentPhase == SlasherPhase.NormalRandom))
                {
                    Debug.Log("[DoorPlanktonSpawner] 15% chance succeeded, spawning Plankton.");
                    SpawnPlankton();
                    hasSpawned = true;
                }
                else
                {
                    Debug.Log("[DoorPlanktonSpawner] 35% chance failed, no plankton this time.");
                }

                hasTriedThisOpen = true;
            }
            else
            {
                Debug.Log("[DoorPlanktonSpawner] Door not past angle threshold yet; no random check yet.");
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

        PlayCameraShake();
        AudioManager.Instance.PlaySFX("sfx_planktonkrab", 1.0f);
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
