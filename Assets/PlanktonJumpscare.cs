using System.Collections;
using System.Collections.Generic;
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

    /// <summary>
    /// Start is called on the frame when a script is enabled just before
    /// any of the Update methods is called the first time.
    /// </summary>
    void Start()
    {
        if (planktonPrefab != null)
        {
            planktonPrefab.SetActive(false);
        }
                // If you want the shaker disabled at first, do so here:
        if (targetCameraShaker != null)
        {
            targetCameraShaker.enabled = false;
        }

        jumpscareTrigger.enabled = false;
    }


    public void TriggerJumpscare()
    {
        jumpscareTrigger.enabled = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Debug.Log("Player entered the jumpscare trigger.");
            SpawnPlankton();
            jumpscareTrigger.enabled = false;
        }
    }

    void SpawnPlankton()
    {
        if (planktonPrefab != null)
        {
            planktonPrefab.SetActive(true);
            Debug.Log("[PlanktonJumpscare] Plankton has been spawned/enabled!");
        }

        // Trigger the camera shake
        PlayCameraShake();

        // Play the plankton SFX
        AudioManager.Instance.PlaySFX("sfx_planktonpower", 1.0f);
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
