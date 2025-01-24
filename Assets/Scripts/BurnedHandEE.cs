using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BurnedHandEE : MonoBehaviour
{
    [SerializeField] private float burnedClipLength = 12f; 
    // Approx length of "sfx_pburned" in seconds. Adjust as needed.

    private bool isBurnedAudioPlaying = false;

    private void OnTriggerStay(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            // Only if user presses E *and* not already playing
            if (Input.GetKeyDown(KeyCode.E) && !isBurnedAudioPlaying)
            {
                Debug.Log("Burned hand");
                AudioManager.Instance.PlaySFX("sfx_pburned", 1.0f);

                // Mark that we're playing the clip so we don't spam
                isBurnedAudioPlaying = true;

                // Start a coroutine that re-allows the clip after some time
                StartCoroutine(ResetBurnedClip());
            }
        }
    }

    private IEnumerator ResetBurnedClip()
    {
        // Wait for the clip to finish or a short cooldown
        yield return new WaitForSeconds(burnedClipLength);
        isBurnedAudioPlaying = false;
    }
}
