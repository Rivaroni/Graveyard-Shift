using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.AI;

[System.Serializable]
public class ScaryEvent
{
    public Transform startTransform; // Start position of the event
    public Transform endTransform; // End position of the event (optional)
    public Vector3 slasherEulerAngles; // Rotation for the slasher
    public float minEventDuration = 5f; // Minimum duration of the event
    public float maxEventDuration = 10f; // Maximum duration of the event
    public float speed = 3.5f;
}

public class ScaryEventManager : MonoBehaviour
{
    public float minCooldown = 10f;
    public float maxCooldown = 30f;
    public List<ScaryEvent> scaryEvents; // List of scary events
    public float playerAvoidanceRadius = 7f; // Radius within which the player should not be present for the event to trigger

    public static bool isScaryEventActive = false; // Static flag to indicate if a scary event is active

    private HashSlingingSlasherAI slasherAI;
    private SlasherManager slasherManager;
    private DoorInteractionAI doorInteractionAI;
    private Transform player; // Reference to the player transform

    private float cooldownTimer;
    private bool triggerScaryEventOnNextSpawn = false;
    private bool playerCaughtDuringEvent = false;
    private bool isEndGameChaseActive = false; // Flag to indicate if the slasher is in the end game chase state
    private bool isSlasherDespawnScheduled = false;
    private bool hasPlayedWindowEvent = false;
    private bool hasPlayedDoorEvent = false;

    public Camera mainCamera;

    private Dictionary<string, string> eventStartSFXMap = new Dictionary<string, string>
    {
        { "DoorTransform", "sfx_doorspawn" },
        { "WindowBeginTransform", "sfx_windowspawn" },
        { "LeftWindowBeginTransform", "sfx_windowspawn" },
        { "RightWindowBeginTransform", "sfx_windowspawn" } // Add sound effect for right window if necessary
    };

    private void PlaySpawnSFX(Transform eventStartTransform)
    {
        foreach (var kvp in eventStartSFXMap)
        {
            if (eventStartTransform.name.Contains(kvp.Key))
            {
//                Debug.Log("Playing: " + kvp.Value);
                AudioManager.Instance.PlaySFXFromSource(kvp.Value, slasherAI.GetComponent<AudioSource>(), 1f, loop: true);
                break;
            }
        }
    }

    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform;
        ResetCooldown();
    }

    public void TriggerInitialScaryEvent()
    {
        StartCoroutine(TriggerInitialScaryEventCoroutine());
    }

    private IEnumerator TriggerInitialScaryEventCoroutine()
    {
        yield return new WaitForSeconds(Random.Range(5f, 20f)); // Wait for a random duration within the first 10 seconds
        TriggerScaryEvent();
    }


    void Update()
    {
        // Handle cooldown timer only if no scary event is active
        if (!isScaryEventActive && cooldownTimer > 0)
        {
            cooldownTimer -= Time.deltaTime;
        }
        else if (!isScaryEventActive && cooldownTimer <= 0 && !triggerScaryEventOnNextSpawn)
        {
            triggerScaryEventOnNextSpawn = true;
        }

        if (isSlasherDespawnScheduled && !slasherAI.IsPlayerInChaseRange())
        {
            slasherManager.DespawnSlasherAfterDelayPublic();
            isSlasherDespawnScheduled = false;
        }
    }

    public bool ShouldTriggerScaryEvent()
    {
        return triggerScaryEventOnNextSpawn && !isScaryEventActive && !isEndGameChaseActive; // Check the end game chase flag
    }

    private bool IsVisibleToCamera(Vector3 position)
    {
        Vector3 viewportPoint = mainCamera.WorldToViewportPoint(position);
        // Check if the point is within the viewport
        return viewportPoint.z > 0 && viewportPoint.x >= 0 && viewportPoint.x <= 1 && viewportPoint.y >= 0 && viewportPoint.y <= 1;
    }



    public void InitializeSlasher(GameObject slasher, SlasherManager manager)
    {
        slasherAI = slasher.GetComponent<HashSlingingSlasherAI>();
        doorInteractionAI = slasher.GetComponent<DoorInteractionAI>();
        slasherManager = manager;

        // Immediately check if a scary event should be triggered
        if (ShouldTriggerScaryEvent())
        {
            TriggerScaryEvent();
        }
        else
        {
            // Only reset cooldown if a scary event is not triggered
            // ResetCooldown();
        }
    }

    public void TriggerScaryEvent(int eventIndex = -1)
    {
        if (slasherAI == null || slasherManager == null)
        {
            Debug.LogWarning("SlasherAI or SlasherManager is not initialized. Cannot trigger scary event.");
            return;
        }

        if (isScaryEventActive || isEndGameChaseActive) // Check the end game chase flag
        {
            Debug.LogWarning("A scary event is already active or end game chase is active. Cannot trigger another one.");
            return;
        }

        ScaryEvent selectedEvent = null;

        // Prioritize window events first
        if (!hasPlayedWindowEvent)
        {
            selectedEvent = scaryEvents
                .Where(e => (e.startTransform.name.Contains("WindowBeginTransform") || e.startTransform.name.Contains("LeftWindowBeginTransform") || e.startTransform.name.Contains("RightWindowBeginTransform")) &&
                            Vector3.Distance(player.position, e.startTransform.position) > playerAvoidanceRadius &&
                            !IsVisibleToCamera(e.startTransform.position))
                .OrderBy(e => Random.value)
                .FirstOrDefault();

            if (selectedEvent != null)
            {
                hasPlayedWindowEvent = true;
            }
        }
        // If a window event has been played, prioritize the door event
        else if (!hasPlayedDoorEvent)
        {
            selectedEvent = scaryEvents
                .Where(e => e.startTransform.name.Contains("Door") &&
                            Vector3.Distance(player.position, e.startTransform.position) > playerAvoidanceRadius &&
                            !IsVisibleToCamera(e.startTransform.position))
                .FirstOrDefault();

            if (selectedEvent != null)
            {
                hasPlayedDoorEvent = true;
            }
        }

        // If both window and door events have been played, stop triggering events
        if (hasPlayedWindowEvent && hasPlayedDoorEvent)
        {
            Debug.Log("All events have been played. No more scary events will be triggered.");
            return;
        }

        if (selectedEvent == null)
        {
            Debug.Log("No valid scary event found. Resetting cooldown.");
            ResetCooldown();
            slasherManager.MoveSlasherToClosestSpawnPoint();
            return;
        }

        // Existing logic for triggering the event
        isScaryEventActive = true;
        triggerScaryEventOnNextSpawn = false;

        // Stop all coroutines in the slasher AI
        slasherAI.StopAllCoroutines();

        // Ensure the slasher is active
        slasherAI.gameObject.SetActive(true);  // <--- Activate the slasher here

        // Transition to a special state for the scary event
        slasherAI.TransitionToState(HashSlingingSlasherAI.AIState.Event);

        // Warp the slasher to the start position
        NavMeshHit hit;
        if (NavMesh.SamplePosition(selectedEvent.startTransform.position, out hit, 1.0f, NavMesh.AllAreas))
        {
            slasherAI.agent.Warp(hit.position);
        }
        else
        {
            Debug.LogError("No NavMesh point found near the start position to warp the slasher.");
        }

        // Set the slasher's rotation manually using the specified Euler angles
        slasherAI.transform.rotation = Quaternion.Euler(selectedEvent.slasherEulerAngles);

        // Set the slasher's speed for this event
        slasherAI.agent.speed = selectedEvent.speed;

//        Debug.Log(selectedEvent.startTransform);
        // Play the spawn sound effect
        PlaySpawnSFX(selectedEvent.startTransform);

        // Disable door interaction if the slasher spawns at the door
        if (selectedEvent.startTransform.name.Contains("Door"))
        {
            doorInteractionAI.SetCanInteractWithDoors(false);
        }

        // Play LeftWindowWalk animation when the slasher spawns at the left window
        if (selectedEvent.startTransform.name.Contains("WindowBeginTransform") || selectedEvent.startTransform.name.Contains("LeftWindowBeginTransform"))
        {
            slasherAI.animator.SetTrigger("playLeftWalk");
        }

        // Play RightWindowWalk animation when the slasher spawns at the right window
        if (selectedEvent.startTransform.name.Contains("LeftWindowBeginTransform"))
        {
            slasherAI.animator.SetTrigger("playRightWalk");
        }

        // Start a coroutine to handle the scary event
        StartCoroutine(HandleScaryEvent(selectedEvent));
    }


    public void ResetCooldown()
    {
        cooldownTimer = Random.Range(minCooldown, maxCooldown);
        triggerScaryEventOnNextSpawn = false;
    }

    private IEnumerator HandleScaryEvent(ScaryEvent scaryEvent)
    {
        float elapsedTime = 0f;
        float maxWaitTime = Random.Range(scaryEvent.minEventDuration, scaryEvent.maxEventDuration);
        bool movingToEndPosition = scaryEvent.endTransform != null;

        if (movingToEndPosition)
        {
            slasherAI.agent.SetDestination(scaryEvent.endTransform.position);
            slasherAI.SetAnimatorState("isWalking", true);
        }
        else
        {
            slasherAI.SetAnimatorState("isWalking", false);
            slasherAI.SetAnimatorState("isRunning", false);
        }

        // Play IdleKnock animation when the slasher spawns at the door
        if (scaryEvent.startTransform.name.Contains("Door"))
        {
            slasherAI.animator.SetTrigger("playIdleKnock");
        }

        while (elapsedTime < maxWaitTime)
        {
            if (slasherAI.IsPlayerInChaseRange() || slasherAI.IsPlayerInCone())
            {
                Debug.Log("Player detected in chase or cone range. Ending scary event early.");
                playerCaughtDuringEvent = true;
                EndScaryEvent();
                yield break;
            }

            // Ensure the slasher AI is active and on the NavMesh before checking remaining distance
            if (movingToEndPosition && slasherAI.agent.enabled && slasherAI.agent.isOnNavMesh && !slasherAI.agent.pathPending && slasherAI.agent.remainingDistance <= 0.5f)
            {
                EndScaryEvent();
                yield break;
            }

            elapsedTime += Time.deltaTime;
            yield return null;
        }

        EndScaryEvent();
    }

    private void EndScaryEvent()
    {
        isScaryEventActive = false;
        AudioManager.Instance.StopSFXLoop(slasherAI.GetComponent<AudioSource>());

        if (playerCaughtDuringEvent)
        {
            Debug.Log("Player caught during scary event. Skipping deactivation and cooldown reset.");
            slasherAI.gameObject.SetActive(true);
            slasherAI.TransitionToState(HashSlingingSlasherAI.AIState.Chasing); // Transition to chasing state

            // Re-enable door interaction after the event
            doorInteractionAI.SetCanInteractWithDoors(true);

            // Reset sound detection cooldown
            SoundDetectionAI soundDetectionAI = slasherAI.GetComponent<SoundDetectionAI>();
            if (soundDetectionAI != null)
            {
                soundDetectionAI.StartCooldown();
            }

            ChaseBehavior chaseBehavior = slasherAI.GetComponent<ChaseBehavior>();
            if (chaseBehavior != null)
            {
                chaseBehavior.StartChase();
            }

            playerCaughtDuringEvent = false;
            isSlasherDespawnScheduled = true;
            return;
        }

        // Play the poof particle effect at the slasher's current position
        slasherManager.PlayPoofParticle(slasherAI.transform.position);

        slasherAI.SetAnimatorState("isWalking", false);
        slasherAI.SetAnimatorState("isRunning", false);

        slasherAI.gameObject.SetActive(false); // Deactivate the slasher

        // Re-enable door interaction after the event
        doorInteractionAI.SetCanInteractWithDoors(true);

        // Notify the slasher manager to resume normal behavior
        if (slasherManager != null)
        {
            slasherManager.OnScaryEventEnd();
        }

        // Reset cooldown after the scary event is completely over
        ResetCooldown();
    }

    public void TriggerEndGameChase()
    {
        isEndGameChaseActive = true;
        // Other logic to start the end game chase
    }

    public void ResetScaryEventFlag()
    {
        triggerScaryEventOnNextSpawn = false;
    }

    void OnDrawGizmos()
    {
        // Draw gizmos for each scary event
        Gizmos.color = Color.red;
        foreach (var scaryEvent in scaryEvents)
        {
            if (scaryEvent.startTransform != null)
            {
                Gizmos.DrawWireSphere(scaryEvent.startTransform.position, playerAvoidanceRadius);
            }
        }
    }
}
