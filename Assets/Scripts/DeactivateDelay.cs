using System.Collections;
using UnityEngine;

public class DeactivateDelay : MonoBehaviour
{
    // Method to call for deactivating the GameObject with a delay
    public void DeactivateAfterDelay(float delay = 0.5f)
    {
        StartCoroutine(DeactivateCoroutine(delay));
    }

    // Coroutine that handles the delay and deactivation
    private IEnumerator DeactivateCoroutine(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        gameObject.SetActive(false);
    }
}
