using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.AI;
using Unity.VisualScripting;

[System.Serializable]
public class ScaryEvent
{
    public Transform startTransform;     // Start position of the event
    public Transform endTransform;       // End position (optional)
    public Vector3 slasherEulerAngles;   // Rotation for the slasher
    public float minEventDuration = 5f;  // Minimum duration of the event
    public float maxEventDuration = 10f; // Maximum duration of the event
    public float speed = 3.5f;
}

public class ScaryEventManager : MonoBehaviour
{
    // -- Intro + Window events
    [Header("Intro Event")]
    public ScaryEvent introEvent;

    [Header("Window Events (One Will Be Chosen Randomly)")]
    public List<ScaryEvent> windowEvents;

    [Header("Common Settings")]
    public float playerAvoidanceRadius = 7f;  // Player must not be within this distance
    public Camera mainCamera;                 // To check if the event start is visible

    public static bool isScaryEventActive = false;
    private bool playerCaughtDuringEvent = false;

    private HashSlingingSlasherAI slasherAI;
    private SlasherManager slasherManager;
    private DoorInteractionAI doorInteractionAI;
    private Transform player;

    // Reintroduced dictionary from older script:
    // Key = substring to match in transform name, Value = SFX clip name
    private Dictionary<string, string> eventStartSFXMap = new Dictionary<string, string>
    {
        { "Door",                "sfx_doorspawn" },
        { "DoorTransform",       "sfx_doorspawn" },  // For transforms literally named "DoorTransform"
        { "WindowBeginTransform","sfx_windowspawn" },
        { "LeftWindowBeginTransform",  "sfx_windowspawn" },
        { "RightWindowBeginTransform", "sfx_windowspawn" }
    };

    /// <summary>
    /// Awake is called when the script instance is being loaded.
    /// </summary>
    void Awake()
    {
        isScaryEventActive = false;
    }

    private void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player")?.transform;
        
    }

    void Update(){
//        Debug.Log("ScaryEventManager is active: " + isScaryEventActive);
    }

    /// <summary>
    /// Called by SlasherManager whenever it spawns the slasher or re-initializes,
    /// so we can store references to the current slasher components.
    /// </summary>
    public void InitializeSlasher(GameObject slasher, SlasherManager manager)
    {
        slasherAI = slasher.GetComponent<HashSlingingSlasherAI>();
        doorInteractionAI = slasher.GetComponent<DoorInteractionAI>();
        slasherManager = manager;
    }

    // ===========================
    //  Intro Events
    // ===========================
    public void TriggerIntroEvent()
    {
        if (introEvent == null)
        {
            Debug.LogWarning("Intro event not assigned!");
            return;
        }

        Debug.Log("[ScaryEventManager] Triggering Intro Event.");
        TriggerSpecificScaryEvent(introEvent, doNotDespawn: true);
    }

    public void TriggerIntroEventCustom()
    {
        if (introEvent == null)
        {
            Debug.LogWarning("No introEvent assigned!");
            return;
        }
        if (isScaryEventActive)
        {
            Debug.LogWarning("Scary event already active. Cannot trigger intro now.");
            return;
        }

        Debug.Log("[ScaryEventManager] Triggering Custom Intro Event.");
        isScaryEventActive = true;
        playerCaughtDuringEvent = false;



        // 1) Force-spawn Slasher
        slasherManager.ForceSpawnAt(introEvent.startTransform, doNotDespawn: true);

        // 2) Stop AI coroutines, set AI to Event state
        slasherAI.StopAllCoroutines();
        slasherAI.gameObject.SetActive(true);
        slasherAI.TransitionToState(HashSlingingSlasherAI.AIState.Event);

        // Warp to intro start transform
        NavMeshHit hit;
        if (NavMesh.SamplePosition(introEvent.startTransform.position, out hit, 2f, NavMesh.AllAreas))
        {
            slasherAI.agent.Warp(hit.position);
        }
        else
        {
            Debug.LogError("No NavMesh near the intro start. Slasher cannot warp.");
        }

        // Rotation, speed
        slasherAI.transform.rotation = Quaternion.Euler(introEvent.slasherEulerAngles);
        slasherAI.agent.speed = introEvent.speed;

        // 3) Start custom intro flow
        StartCoroutine(HandleIntroEventCoroutine(introEvent));
    }

    private IEnumerator HandleIntroEventCoroutine(ScaryEvent ev)
    {
        // 1) Stand still
        float standStillTime = 4f; 
//        Debug.Log($"[ScaryEventManager] Intro stand time: {standStillTime} sec.");
        slasherAI.SetAnimatorState("isWalking", false);
        slasherAI.SetAnimatorState("isRunning", false);

        float t = 0f;
        while (t < standStillTime)
        {
            if (slasherAI.IsPlayerInChaseRange() || slasherAI.IsPlayerInCone())
            {
                playerCaughtDuringEvent = true;
                EndScaryEvent();
                yield break;
            }
            t += Time.deltaTime;
            yield return null;
        }

        // 2) Walk to door if there's an endTransform
        if (ev.endTransform != null)
        {
            slasherAI.SetAnimatorState("isWalking", true);
            slasherAI.agent.SetDestination(ev.endTransform.position);
            AudioManager.Instance.PlaySFX("sfx_slashersword", 0.1f);

            // Possibly disable door interaction
            if (doorInteractionAI != null)
                doorInteractionAI.SetCanInteractWithDoors(false);

            // Wait until arrived or see player
            while (true)
            {
                if (slasherAI.IsPlayerInChaseRange() || slasherAI.IsPlayerInCone())
                {
                    playerCaughtDuringEvent = true;
                    EndScaryEvent();
                    yield break;
                }

                if (!slasherAI.agent.pathPending 
                    && slasherAI.agent.remainingDistance <= 0.5f 
                    && slasherAI.agent.velocity.magnitude < 0.1f)
                {
                    break; // arrived
                }
                yield return null;
            }

            // *** NEW SECTION: Raycast Check Before Knocking ***
            // Define the raycast parameters
            Vector3 rayOrigin = slasherAI.transform.position + Vector3.up * 1.5f; // Slightly above ground
            Vector3 rayDirection = slasherAI.transform.forward;
            float rayDistance = 5f; // Adjust as needed

            Debug.DrawRay(rayOrigin, rayDirection * rayDistance, Color.red, 2f); // For debugging

            RaycastHit hitInfo;
            bool hit = Physics.Raycast(rayOrigin, rayDirection, out hitInfo, rayDistance, LayerMask.GetMask("Obstacle")); // Adjust layer mask if needed

            if (hit && hitInfo.collider != null)
            {
                DoorController doorController = hitInfo.collider.GetComponent<DoorController>();
                if (doorController != null)
                {
                    // Door detected, proceed to knock
                    Debug.Log("[ScaryEventManager] DoorController detected. Proceeding to knock.");
                }
                else
                {
                    // No DoorController found, initiate chase
                    Debug.Log("[ScaryEventManager] No DoorController detected. Initiating chase.");
                    playerCaughtDuringEvent = true;
                    EndScaryEvent();
                    yield break;
                }
            }
            else
            {
                // Raycast did not hit anything, initiate chase
                Debug.Log("[ScaryEventManager] Raycast did not hit any object. Initiating chase.");
                playerCaughtDuringEvent = true;
                EndScaryEvent();
                yield break;
            }
            // *** END OF NEW SECTION ***

            // 3) Knock
            slasherAI.SetAnimatorState("isWalking", false);
            slasherAI.animator.SetTrigger("playIdleKnock");
            Debug.Log("[ScaryEventManager] Slasher is knocking at the door.");
            PlaySpawnSFX(introEvent.endTransform);

            float knockTime = 2f;
            float kTimer = 0f;
            while (kTimer < knockTime)
            {
                if (slasherAI.IsPlayerInChaseRange() || slasherAI.IsPlayerInCone())
                {
                    playerCaughtDuringEvent = true;
                    EndScaryEvent();
                    yield break;
                }
                kTimer += Time.deltaTime;
                yield return null;
            }
        }

        // 4) Wait the normal event duration
        float eventDuration = Random.Range(ev.minEventDuration, ev.maxEventDuration);
        Debug.Log($"[ScaryEventManager] Intro main event duration: {eventDuration} sec.");
        float elapsed = 0f;

        while (elapsed < eventDuration)
        {
            if (slasherAI.IsPlayerInChaseRange() || slasherAI.IsPlayerInCone())
            {
                playerCaughtDuringEvent = true;
                EndScaryEvent();
                yield break;
            }
            elapsed += Time.deltaTime;
            yield return null;
        }

        // Done => Poof away
        EndScaryEvent();
    }


    // ===========================
    //  Window Event
    // ===========================
    public void TriggerWindowEvent()
    {
        if (!player)
            player = GameObject.FindGameObjectWithTag("Player")?.transform;

        var validWindowEvents = windowEvents
            .Where(e => e.startTransform != null)
            .Where(e => IsWindow(e.startTransform.name))
            .Where(e => Vector3.Distance(player.position, e.startTransform.position) > playerAvoidanceRadius)
            .Where(e => !IsTransformVisibleToCamera(e.startTransform))
            .ToList();

        if (validWindowEvents.Count == 0)
        {
            Debug.Log("[ScaryEventManager] No valid window event found. Skipping or fallback.");
            slasherManager.SetPhase(SlasherPhase.NormalRandom);
            return;
        }

        int index = Random.Range(0, validWindowEvents.Count);
        ScaryEvent chosen = validWindowEvents[index];

        Debug.Log("[ScaryEventManager] Triggering random window event: " + chosen.startTransform.name);
        TriggerSpecificScaryEvent(chosen, doNotDespawn: true);
    }

    // ===========================
    //  Shared forced event logic
    // ===========================
    public void TriggerSpecificScaryEvent(ScaryEvent scaryEvent, bool doNotDespawn)
    {
        if (slasherAI == null || slasherManager == null)
        {
            Debug.LogWarning("SlasherAI or SlasherManager is null. Cannot trigger event.");
            return;
        }
        if (isScaryEventActive)
        {
            Debug.LogWarning("A scary event is already active.");
            return;
        }

        isScaryEventActive = true;
        playerCaughtDuringEvent = false;

        // Force spawn so no random despawn
        slasherManager.ForceSpawnAt(scaryEvent.startTransform, doNotDespawn);

        // Stop AI coroutines, set event state
        slasherAI.StopAllCoroutines();
        slasherAI.gameObject.SetActive(true);
        slasherAI.TransitionToState(HashSlingingSlasherAI.AIState.Event);

        // NavMesh warp
        NavMeshHit hit;
        if (NavMesh.SamplePosition(scaryEvent.startTransform.position, out hit, 1.0f, NavMesh.AllAreas))
        {
            slasherAI.agent.Warp(hit.position);
        }
        else
        {
            Debug.LogError("No NavMesh point near event start. Slasher cannot warp.");
        }

        // Rotation, speed
        slasherAI.transform.rotation = Quaternion.Euler(scaryEvent.slasherEulerAngles);
        slasherAI.agent.speed = scaryEvent.speed;

        // If door, disable door usage
        if (IsDoor(scaryEvent.startTransform.name))
        {
            doorInteractionAI?.SetCanInteractWithDoors(false);
        }

        // If window, do left/right walk animations
        if (IsWindow(scaryEvent.startTransform.name))
        {
            if (scaryEvent.startTransform.name.Contains("LeftWindowBeginTransform"))
            {
                Debug.Log("[WindowEvent] TRIGGER: playLeftWalk");
                slasherAI.animator.SetTrigger("playRightWalk");
            }
            else if (scaryEvent.startTransform.name.Contains("WindowBeginTransform"))
            {
                Debug.Log("[WindowEvent] TRIGGER: playRightWalk");
                slasherAI.animator.SetTrigger("playLeftWalk");
            }
        }   
        else if (IsDoor(scaryEvent.startTransform.name))
        {
            slasherAI.animator.SetTrigger("playIdleKnock");
        }

        // Reintroduced dictionary-based spawn SFX
        PlaySpawnSFX(scaryEvent.startTransform);

        // Start main routine
        StartCoroutine(HandleScaryEvent(scaryEvent));
    }

    private IEnumerator HandleScaryEvent(ScaryEvent ev)
    {
        float elapsedTime = 0f;
        float maxWait = Random.Range(ev.minEventDuration, ev.maxEventDuration);
        bool movingToEndPosition = (ev.endTransform != null);

        // +++ NEW: Check if this is a “window” event
        bool isWindowEvent = IsWindow(ev.startTransform.name);

        // If there's an endTransform, we want the slasher to walk there, 
        // but only set the normal "isWalking" bool if NOT a window event
        if (movingToEndPosition)
        {
            // If NOT a window event, we do the normal isWalking animation
            if (!isWindowEvent)
            {
                slasherAI.SetAnimatorState("isWalking", true);
            }
            else
            {
                // If it's a window event, we skip setting isWalking = true 
                // because we want the custom "playLeftWalk" / "playRightWalk"
                // that was already triggered in TriggerSpecificScaryEvent
                Debug.Log("[HandleScaryEvent] Skipping normal 'isWalking' because this is a WINDOW event.");
                slasherAI.SetAnimatorState("isWalking", false);
                if (ev.startTransform.name.Contains("LeftWindowBeginTransform"))
                {
                    Debug.Log("[WindowEvent] TRIGGER: playLeftWalk");
                    slasherAI.animator.SetTrigger("playRightWalk");
                }
                else if (ev.startTransform.name.Contains("WindowBeginTransform"))
                {
                    Debug.Log("[WindowEvent] TRIGGER: playRightWalk");
                    slasherAI.animator.SetTrigger("playLeftWalk");
                }
            }

            // Actually set the path
            slasherAI.agent.SetDestination(ev.endTransform.position);
        }
        else
        {
            // If no endTransform, we do standard idle/stop
            slasherAI.SetAnimatorState("isWalking", false);
            slasherAI.SetAnimatorState("isRunning", false);
        }

        // The rest is the same
        while (elapsedTime < maxWait)
        {
            // If sees player => break early
            if (slasherAI.IsPlayerInChaseRange() || slasherAI.IsPlayerInCone())
            {
                Debug.Log("Player spotted => end event early.");
                playerCaughtDuringEvent = true;
                EndScaryEvent();
                yield break;
            }

            // If we have an end position and arrived, end event
            if (movingToEndPosition && slasherAI.agent.enabled
                && slasherAI.agent.isOnNavMesh
                && !slasherAI.agent.pathPending
                && slasherAI.agent.remainingDistance <= 0.5f)
            {
                EndScaryEvent();
                yield break;
            }

            elapsedTime += Time.deltaTime;
            yield return null;
        }

        // Time's up => end normally
        EndScaryEvent();
    }


    private void EndScaryEvent()
    {
        AudioManager.Instance.StopSFXLoop(slasherAI.GetComponent<AudioSource>());

        if (playerCaughtDuringEvent)
        {
            Debug.Log("Player caught => slasher chase.");
            slasherAI.gameObject.SetActive(true);
            slasherAI.TransitionToState(HashSlingingSlasherAI.AIState.Chasing);

            doorInteractionAI?.SetCanInteractWithDoors(true);

            var soundDetectionAI = slasherAI.GetComponent<SoundDetectionAI>();
            if (soundDetectionAI != null)
                soundDetectionAI.StartCooldown();

            var chaseBehavior = slasherAI.GetComponent<ChaseBehavior>();
            if (chaseBehavior != null)
                chaseBehavior.StartChase();

            playerCaughtDuringEvent = false;

            slasherManager.DespawnSlasherAfterChase(10f);
        }
        else
        {
            // Normal end => poof
            slasherManager.PlayPoofParticle(slasherAI.transform.position);

            slasherAI.SetAnimatorState("isWalking", false);
            slasherAI.SetAnimatorState("isRunning", false);

            slasherAI.gameObject.SetActive(false);

            doorInteractionAI?.SetCanInteractWithDoors(true);

            slasherManager.OnScaryEventEnd();

            if (slasherManager.CurrentPhase == SlasherPhase.WindowEvent)
            {
                Debug.Log("[ScaryEventManager] Window event ended. Now entering NormalRandom logic.");
                slasherManager.SetPhase(SlasherPhase.NormalRandom);
            }
        }

        isScaryEventActive = false;
    }

    // -------------------------------------
    // Helper checks
    // -------------------------------------
    private bool IsWindow(string name)
    {
        return (name.Contains("WindowBeginTransform") 
                || name.Contains("LeftWindowBeginTransform") 
                || name.Contains("RightWindowBeginTransform"));
    }
    private bool IsDoor(string name)
    {
        return (name.Contains("Door"));
    }

    private bool IsTransformVisibleToCamera(Transform t)
    {
        if (!mainCamera) return false;
        var vp = mainCamera.WorldToViewportPoint(t.position);
        return (vp.z > 0 && vp.x >= 0 && vp.x <= 1 && vp.y >= 0 && vp.y <= 1);
    }

    /// <summary>
    /// Uses the dictionary to find a matching SFX key and play it in a loop from Slasher’s AudioSource.
    /// </summary>
    private void PlaySpawnSFX(Transform eventStart)
    {
        if (!slasherAI) return;
        var audioSrc = slasherAI.GetComponent<AudioSource>();
        if (!audioSrc) return;

        // Check the dictionary for keys like "DoorTransform", "WindowBeginTransform"...
        foreach (var kvp in eventStartSFXMap)
        {
            // If the transform’s name contains that key
            if (eventStart.name.Contains(kvp.Key))
            {
                AudioManager.Instance.PlaySFXFromSource(kvp.Value, audioSrc, 1f, loop: true);
                break;
            }
        }
    }
}
