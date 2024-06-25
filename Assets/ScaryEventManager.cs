using UnityEngine;
using System.Collections;
using UnityEngine.AI;

public class ScaryEventManager : MonoBehaviour
{
    public float minCooldown = 10f;
    public float maxCooldown = 30f;
    public Transform doorTransform; // Transform of the door where the slasher will spawn
    public Vector3 slasherEulerAngles; // Manually set rotation for the slasher in the inspector

    public float minEventDuration = 5f; // Minimum duration of the scary event
    public float maxEventDuration = 10f; // Maximum duration of the scary event
    public float playerAvoidanceRadius = 7f; // Radius within which the player should not be present for the event to trigger

    public static bool isScaryEventActive = false; // Static flag to indicate if a scary event is active

    private HashSlingingSlasherAI slasherAI;
    private SlasherManager slasherManager;
    private Transform player; // Reference to the player transform

    private float cooldownTimer;
    private bool triggerScaryEventOnNextSpawn = false;

    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform;
        Debug.Log("ScaryEventManager started.");
        ResetCooldown();
    }

    void Update()
    {
        // Handle cooldown timer
        if (cooldownTimer > 0)
        {
            cooldownTimer -= Time.deltaTime;
            //Debug.Log("Cooldown timer: " + cooldownTimer.ToString("F2") + " seconds remaining.");
        }
        else if (!triggerScaryEventOnNextSpawn)
        {
            triggerScaryEventOnNextSpawn = true;
            Debug.Log("Cooldown finished. Scary event will trigger on next spawn.");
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

        if (Vector3.Distance(player.position, doorTransform.position) < playerAvoidanceRadius)
        {
            Debug.Log("Player is too close to the event location. Skipping scary event and resetting cooldown.");
            ResetCooldown();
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

        Debug.Log("Scary event triggered. Slasher will stay in event for a random duration.");

        // Start a coroutine to disappear and then notify the manager to resume normal behavior
        StartCoroutine(DisappearAndNotifyManager());
    }

    public void ResetCooldown()
    {
        cooldownTimer = Random.Range(minCooldown, maxCooldown);
        triggerScaryEventOnNextSpawn = false; // Make sure this is reset only here
        Debug.Log("Cooldown reset. New cooldown timer: " + cooldownTimer.ToString("F2") + " seconds.");
    }

    IEnumerator DisappearAndNotifyManager()
    {
        float elapsedTime = 0f;
        float maxWaitTime = Random.Range(minEventDuration, maxEventDuration);

        while (elapsedTime < maxWaitTime)
        {
            if (slasherAI.IsPlayerInChaseRange() || slasherAI.IsPlayerInCone())
            {
                Debug.Log("Player detected in chase or cone range. Ending scary event early.");
                isScaryEventActive = false;
                slasherAI.gameObject.SetActive(true);
                slasherAI.enabled = true;
                slasherAI.ResetBehavior();

                // Reset sound detection cooldown
                SoundDetectionAI soundDetectionAI = slasherAI.GetComponent<SoundDetectionAI>();
                if (soundDetectionAI != null)
                {
                    soundDetectionAI.ResetSoundCooldown();
                }

                ChaseBehavior chaseBehavior = slasherAI.GetComponent<ChaseBehavior>();
                if (chaseBehavior != null)
                {
                    chaseBehavior.StartChase();
                }

                yield break;
            }

            elapsedTime += Time.deltaTime;
            yield return null;
        }

        // Deactivate the slasher after the wait time if the player is not detected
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

    void OnDrawGizmos()
    {
        if (doorTransform != null)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawWireSphere(doorTransform.position, playerAvoidanceRadius);
        }
    }

}
