using UnityEngine;
using System.Collections;
using UnityEngine.AI;

public class ScaryEventManager : MonoBehaviour
{
    public float minCooldown = 10f;
    public float maxCooldown = 30f;
    public Transform doorTransform; // Transform of the door where the slasher will spawn
    public Vector3 slasherEulerAngles; // Manually set rotation for the slasher in the inspector

    private HashSlingingSlasherAI slasherAI;
    private SlasherManager slasherManager;

    private float cooldownTimer;
    private bool triggerScaryEventOnNextSpawn = false;
    private bool isScaryEventActive = false;

    void Start()
    {
        Debug.Log("ScaryEventManager started.");
        ResetCooldown();
        StartCoroutine(CooldownRoutine());
    }

    IEnumerator CooldownRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(1f);
            cooldownTimer -= 1f;

            if (cooldownTimer <= 0f)
            {
                triggerScaryEventOnNextSpawn = true;
                Debug.Log("Cooldown finished. Scary event will trigger on next spawn.");

            }
        }
    }

    public bool ShouldTriggerScaryEvent()
    {
        return triggerScaryEventOnNextSpawn && !isScaryEventActive;
    }

    public void InitializeSlasher(GameObject slasher, SlasherManager manager)
    {
        slasherAI = slasher.GetComponent<HashSlingingSlasherAI>();
        slasherManager = manager;

        // Immediately check if a scary event should be triggered
        if (ShouldTriggerScaryEvent())
        {
            TriggerScaryEvent();
        }
        else
        {
            // Only reset cooldown if a scary event is not triggered
            ResetCooldown();
        }
    }

    public void TriggerScaryEvent()
    {
        if (slasherAI == null || slasherManager == null)
        {
            Debug.LogWarning("SlasherAI or SlasherManager is not initialized. Cannot trigger scary event.");
            return;
        }

        if (isScaryEventActive)
        {
            Debug.LogWarning("A scary event is already active. Cannot trigger another one.");
            return;
        }

        isScaryEventActive = true;

        // Stop all coroutines in the slasher AI
        slasherAI.StopAllCoroutines();

        // Disable the AI behavior for the scary event
        slasherAI.enabled = false;
        slasherAI.animator.SetBool("isWalking", false);

        // Warp the slasher to the door position
        NavMeshHit hit;
        if (NavMesh.SamplePosition(doorTransform.position, out hit, 1.0f, NavMesh.AllAreas))
        {
            slasherAI.agent.Warp(hit.position);
        }
        else
        {
            Debug.LogError("No NavMesh point found near the door to warp the slasher.");
        }

        // Set the slasher's rotation manually using the specified Euler angles
        slasherAI.transform.rotation = Quaternion.Euler(slasherEulerAngles);

        Debug.Log("Scary event triggered. Slasher will stay in event for 5 seconds.");

        // Start a coroutine to disappear and then notify the manager to resume normal behavior
        StartCoroutine(DisappearAndNotifyManager());
    }

    public void ResetCooldown()
    {
        cooldownTimer = Random.Range(minCooldown, maxCooldown);
        triggerScaryEventOnNextSpawn = false; // Make sure this is reset only here
    }


    IEnumerator DisappearAndNotifyManager()
    {
        // Wait for a few seconds before disappearing
        yield return new WaitForSeconds(5f);

        // Deactivate the slasher
        slasherAI.gameObject.SetActive(false);

        // Notify the slasher manager to resume normal behavior
        if (slasherManager != null)
        {
            slasherManager.OnScaryEventEnd();
            Debug.Log("Scary event ended. Going back to normal behavior.");
        }

        // Reset cooldown after the scary event is completely over
        ResetCooldown();
        isScaryEventActive = false;
        triggerScaryEventOnNextSpawn = false;
    }

    public void ResetScaryEventFlag()
    {
        triggerScaryEventOnNextSpawn = false;
    }
}
