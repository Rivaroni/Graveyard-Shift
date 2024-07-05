using UnityEngine;
using System.Collections;
using UnityEngine.AI;
using DG.Tweening;

public class SoundDetectionAI : MonoBehaviour
{
    private NavMeshAgent agent;
    private HashSlingingSlasherAI slasherAI;
    private Animator animator;

    private Vector3 lastHeardSoundPosition;
    private float lastSoundResponseTime = -Mathf.Infinity;
    public float initialSoundResponseCooldown = 30f;
    public float cooldownIncreaseFactor = 5f;
    private float currentCooldown;

    public float minInvestigationDuration = 5.0f;
    public float maxInvestigationDuration = 10.0f;
    public float wanderRadius = 5f; // Radius for wandering around the sound position
    public float waitTimeBetweenPoints = 1.0f;

    private float investigationEndTime;
    private bool isCooldownActive = false;
    private float cooldownEndTime;

    private bool isLookTowardsSoundCooldownActive = false;
    public float lookTowardsSoundCooldown = 10f;
    public float lookCooldownTimer; // Public property to display cooldown timer in the inspector
    private float lookTowardsSoundCooldownEndTime;

    private ChaseBehavior chaseBehavior;
    private Coroutine currentInvestigationCoroutine;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        chaseBehavior = GetComponent<ChaseBehavior>();
        slasherAI = GetComponent<HashSlingingSlasherAI>();
        animator = GetComponent<Animator>();
        currentCooldown = initialSoundResponseCooldown;

        if (SoundEventSystem.Instance != null)
        {
            SoundEventSystem.Instance.OnSoundGenerated += OnSoundHeard;
        }
        else
        {
            Debug.LogError("SoundEventSystem.Instance is null!");
        }
    }

    void OnDestroy()
    {
        if (SoundEventSystem.Instance != null)
        {
            SoundEventSystem.Instance.OnSoundGenerated -= OnSoundHeard;
        }
    }

    void Update()
    {
        if (slasherAI.CurrentState == HashSlingingSlasherAI.AIState.Investigating)
        {
            float timeLeft = investigationEndTime - Time.time;
            if (timeLeft <= 0)
            {
                Debug.Log("Investigation time is up, stopping investigation.");
                StopInvestigation();
            }
            else
            {
                // Debug.Log($"Investigating. Time left: {timeLeft} seconds.");
            }
        }

        if (isCooldownActive)
        {
            float cooldownTimeLeft = cooldownEndTime - Time.time;

            if (cooldownTimeLeft <= 0)
            {
                isCooldownActive = false;
                currentCooldown = initialSoundResponseCooldown;
                Debug.Log("Cooldown period is over. Ready to respond to new sounds.");
            }
            else
            {
                // Debug.Log($"Cooldown active. Time left: {cooldownTimeLeft} seconds.");
            }
        }

        if (isLookTowardsSoundCooldownActive && slasherAI.CurrentState != HashSlingingSlasherAI.AIState.Investigating)
        {
            float lookCooldownTimeLeft = lookTowardsSoundCooldownEndTime - Time.time;

            if (lookCooldownTimeLeft <= 0)
            {
                isLookTowardsSoundCooldownActive = false;
                Debug.Log("Look towards sound cooldown period is over.");
            }

            lookCooldownTimer = lookCooldownTimeLeft; // Update the timer in the inspector
        }
    }

    public void OnSoundHeard(Vector3 soundPosition, float radius, float alertLevel)
    {
        if (!gameObject.activeInHierarchy || !agent.isOnNavMesh || ScaryEventManager.isScaryEventActive)
        {
            // Debug.Log("Sound heard but investigation can't start. AI is inactive, not on NavMesh, or scary event is active.");
            return;
        }

        // If the slasher is already chasing, ignore all alerts
        if (slasherAI.IsChasing)
        {
            // Debug.Log("Sound heard but ignoring it since slasher is already chasing.");
            return;
        }

        float distanceToSound = Vector3.Distance(transform.position, soundPosition);
        if (distanceToSound > radius)
        {
            // Debug.Log($"Sound is too far to investigate. Distance to sound: {distanceToSound}");
            return;
        }

        // Alert level 2 should always trigger instantly, bypass cooldown check and should only play once
        if (alertLevel >= 2f)
        {
            if (!slasherAI.IsChasing)
            {
                slasherAI.IsChasing = true;
                agent.speed = chaseBehavior.chaseSpeed;
                agent.SetDestination(soundPosition);
                animator.SetBool("isRunning", true);
                animator.SetBool("isWalking", false);
                lastSoundResponseTime = Time.time;
                ResetLookCooldown(); // Reset the look cooldown when chase begins
                Debug.Log("High alert level, starting chase.");
            }
            return;
        }

        // Prevent any action if look cooldown is active
        if (isLookTowardsSoundCooldownActive)
        {
            // Debug.Log("Sound heard but ignoring it due to active look towards sound cooldown.");
            return;
        }

        // Check for cooldown for other alert levels
        if (Time.time < lastSoundResponseTime + currentCooldown)
        {
            // Debug.Log($"Sound heard but ignoring it due to active cooldown. Cooldown time left: {lastSoundResponseTime + currentCooldown - Time.time}");
            return;
        }

        if (alertLevel >= 1.5f)
        {
            lastSoundResponseTime = Time.time;
            currentCooldown += cooldownIncreaseFactor;
            lastHeardSoundPosition = soundPosition; // Save the sound position
            animator.SetBool("isRunning", true);
            animator.SetBool("isWalking", false);
            Debug.Log("Alert level >= 1.5, investigating sound.");

            StopCurrentInvestigationCoroutine(); // Stop current investigation coroutine if any
            slasherAI.TransitionToState(HashSlingingSlasherAI.AIState.Investigating);
            currentInvestigationCoroutine = StartCoroutine(InvestigateSound());
        }
        else if (alertLevel >= 1f)
        {
            lastHeardSoundPosition = soundPosition; // Save the sound position
            Debug.Log("Alert level >= 1, moving towards sound.");

            if (!isLookTowardsSoundCooldownActive)
            {
                StopCurrentInvestigationCoroutine(); // Stop current investigation coroutine if any
                currentInvestigationCoroutine = StartCoroutine(LookTowardsSoundAndMove(soundPosition));
            }
        }
    }

    private IEnumerator LookTowardsSoundAndMove(Vector3 soundPosition)
    {
        Debug.Log("Started LookTowardsSoundAndMove coroutine.");

        // Ensure the agent is on a NavMesh before proceeding
        if (!agent.isOnNavMesh)
        {
            Debug.LogError("NavMeshAgent is not on a NavMesh.");
            yield break;
        }

        isLookTowardsSoundCooldownActive = true;
        lookTowardsSoundCooldownEndTime = Time.time + lookTowardsSoundCooldown;

        Vector3 targetPosition = GetRandomPointAround(soundPosition, 2.0f, Vector3.zero);

        // Ensure the agent is on a NavMesh before setting the destination
        if (agent.isOnNavMesh)
        {
            agent.speed = 3.0f; // Move slowly towards the sound
            agent.SetDestination(targetPosition);
            animator.SetBool("isWalking", true);

            float pathCalculationTimeout = 5.0f; // Time in seconds to force path recalculation
            float pathCalculationStartTime = Time.time;

            while (agent.pathPending || agent.remainingDistance > 0.5f)
            {
                slasherAI.CheckForPlayer(); // Check for the player while moving

                if (slasherAI.IsChasing)
                {
                    Debug.Log("Player spotted during move, starting chase.");
                    yield break;
                }

                // If the path is not calculated within the timeout, force recalculation
                if (Time.time - pathCalculationStartTime > pathCalculationTimeout)
                {
                    agent.SetDestination(targetPosition);
                    pathCalculationStartTime = Time.time;
                }

                // Check if a door opened and recalculates the path
                if (slasherAI.doorInteraction.WasDoorOpened)
                {
                    RecalculatePath(targetPosition);
                    slasherAI.doorInteraction.ResetDoorOpenedFlag();
                }

                yield return null;
            }

            animator.SetBool("isWalking", false);
            Debug.Log("Reached target position in LookTowardsSoundAndMove coroutine.");
        }
        else
        {
            Debug.LogError("NavMeshAgent is not on a NavMesh while setting destination.");
        }
    }

    private Vector3 GetRandomPointAround(Vector3 origin, float radius, Vector3 lastPoint)
    {
        Vector3 randomPoint;
        float edgeOffset = 1.0f; // Define an offset to avoid clipping through walls

        for (int i = 0; i < 30; i++) // Attempt to find a valid point up to 30 times
        {
            randomPoint = new Vector3(
                Random.Range(origin.x - radius + edgeOffset, origin.x + radius - edgeOffset),
                origin.y,
                Random.Range(origin.z - radius + edgeOffset, origin.z + radius - edgeOffset)
            );

            if (randomPoint == lastPoint)
                continue;

            NavMeshHit hit;
            if (NavMesh.SamplePosition(randomPoint, out hit, radius, NavMesh.AllAreas))
            {
                return hit.position;
            }
        }

        // Fallback in case no valid point is found
        return origin;
    }

    private IEnumerator InvestigateSound()
    {
        Debug.Log("Started InvestigateSound coroutine.");

        if (!gameObject.activeInHierarchy || !agent.isOnNavMesh)
        {
            Debug.Log("Agent is inactive or not on NavMesh, stopping investigation.");
            yield break;
        }

        agent.speed = 3.0f; // Bump up the patrol speed
        animator.SetBool("isWalking", true);
        animator.SetBool("isRunning", false);

        float investigationDuration = Random.Range(minInvestigationDuration, maxInvestigationDuration);
        investigationEndTime = Time.time + investigationDuration;

        Debug.Log("Investigation started. Duration: " + investigationDuration + " seconds.");

        while (Time.time < investigationEndTime && agent.isOnNavMesh && slasherAI.CurrentState == HashSlingingSlasherAI.AIState.Investigating)
        {
            // Check if the slasher is still active
            if (!gameObject.activeInHierarchy)
            {
                Debug.Log("Slasher despawned during investigation, stopping investigation.");
                StopInvestigation();
                yield break;
            }

            Debug.Log("Investigating. Time left: " + (investigationEndTime - Time.time) + " seconds.");

            // Set destination to the last heard sound position
            agent.SetDestination(lastHeardSoundPosition);

            float pathCalculationTimeout = 5.0f; // Time in seconds to force path recalculation
            float pathCalculationStartTime = Time.time;

            while (agent.pathPending || agent.remainingDistance > 0.5f)
            {
                slasherAI.CheckForPlayer(); // Check for the player while moving

                if (slasherAI.IsChasing)
                {
                    Debug.Log("Player spotted during move, starting chase.");
                    yield break;
                }

                // If the path is not calculated within the timeout, force recalculation
                if (Time.time - pathCalculationStartTime > pathCalculationTimeout)
                {
                    agent.SetDestination(lastHeardSoundPosition);
                    pathCalculationStartTime = Time.time;
                }

                // If a door was opened, recalculate the path
                if (slasherAI.doorInteraction.WasDoorOpened)
                {
                    RecalculatePath(lastHeardSoundPosition);
                    slasherAI.doorInteraction.ResetDoorOpenedFlag();
                }

                yield return null;
            }

            // Once the agent reaches the destination, start wandering around the point
            yield return StartCoroutine(WanderAroundPoint(lastHeardSoundPosition, wanderRadius));

            slasherAI.CheckForPlayer();

            if (slasherAI.IsChasing || slasherAI.CurrentState != HashSlingingSlasherAI.AIState.Investigating)
            {
                Debug.Log("Investigation interrupted. Ending investigation.");
                yield break;
            }
        }

        StopInvestigation();
    }

    private IEnumerator WanderAroundPoint(Vector3 centerPoint, float radius)
    {
        Debug.Log("Started WanderAroundPoint coroutine.");

        Vector3 lastWanderPoint = Vector3.zero;
        float closeEnoughDistance = 2.0f; // Define what "close enough" means

        while (slasherAI.CurrentState == HashSlingingSlasherAI.AIState.Investigating && agent.isOnNavMesh)
        {
            // Check if the slasher is still active
            if (!gameObject.activeInHierarchy)
            {
                Debug.Log("Slasher despawned during wandering, stopping investigation.");
                StopInvestigation();
                yield break;
            }

            Vector3 wanderTarget = GetRandomPointAround(centerPoint, radius, lastWanderPoint);
            lastWanderPoint = wanderTarget;

            if (agent.isOnNavMesh)
            {
                agent.SetDestination(wanderTarget);
            }
            else
            {
                Debug.LogError("NavMeshAgent is not on a NavMesh while setting wander target.");
                yield break;
            }

            float pathCalculationTimeout = 5.0f; // Time in seconds to force path recalculation
            float pathCalculationStartTime = Time.time;

            while (agent.pathPending || (agent.isOnNavMesh && agent.remainingDistance > closeEnoughDistance))
            {
                slasherAI.CheckForPlayer();
                slasherAI.doorInteraction.CheckForDoors(); // Check for doors while moving

                if (slasherAI.doorInteraction.WasDoorOpened)
                {
                    RecalculatePath(wanderTarget);
                    slasherAI.doorInteraction.ResetDoorOpenedFlag();
                }

                // If the path is not calculated within the timeout, force recalculation
                if (Time.time - pathCalculationStartTime > pathCalculationTimeout)
                {
                    agent.SetDestination(wanderTarget);
                    pathCalculationStartTime = Time.time;
                }

                if (slasherAI.IsChasing || slasherAI.CurrentState != HashSlingingSlasherAI.AIState.Investigating)
                {
                    Debug.Log("Ending wandering due to chase or stopping investigation.");
                    yield break;
                }

                // Check if the slasher is still active
                if (!gameObject.activeInHierarchy)
                {
                    Debug.Log("Slasher despawned during wandering, stopping investigation.");
                    StopInvestigation();
                    yield break;
                }

                yield return null;
            }

            agent.isStopped = true;
            animator.SetBool("isWalking", false);
            animator.SetBool("isLookingAround", true);
            animator.Update(0); // Force the animator to update

            Debug.Log("Reached wander point, looking around.");

            yield return new WaitForSeconds(waitTimeBetweenPoints); // Duration of looking around

            animator.SetBool("isLookingAround", false);
            animator.Update(0); // Force the animator to update
            agent.isStopped = false;
            animator.SetBool("isWalking", true);
        }
    }

    private void StopCurrentInvestigationCoroutine()
    {
        if (currentInvestigationCoroutine != null)
        {
            StopCoroutine(currentInvestigationCoroutine);
            currentInvestigationCoroutine = null;
        }
    }

    public void StopInvestigation()
    {
        slasherAI.TransitionToState(HashSlingingSlasherAI.AIState.Searching);
        StopCurrentInvestigationCoroutine();
        agent.isStopped = true;
        animator.SetBool("isWalking", false);
        animator.SetBool("isLookingAround", false);
        Debug.Log("Finished investigating sound, stopping all coroutines.");
        StartCooldown();
    }

    private void StartCooldown()
    {
        isCooldownActive = true;
        cooldownEndTime = Time.time + currentCooldown;
        if (slasherAI.CurrentState != HashSlingingSlasherAI.AIState.Investigating)
        {
            ResetLookCooldown(); // Reset look cooldown only if not investigating
        }
    }

    private void RecalculatePath(Vector3 destination)
    {
        NavMeshPath path = new NavMeshPath();
        agent.CalculatePath(destination, path);
        agent.SetPath(path);
    }

    public void ResetSoundCooldown()
    {
        currentCooldown = initialSoundResponseCooldown;
        isCooldownActive = false;
        lastSoundResponseTime = -Mathf.Infinity;
        ResetLookCooldown();
        Debug.Log("All sound detection cooldowns reset to initial values.");
    }

    private void ResetLookCooldown()
    {
        isLookTowardsSoundCooldownActive = true;
        lookTowardsSoundCooldownEndTime = Time.time + lookTowardsSoundCooldown;
        lookCooldownTimer = lookTowardsSoundCooldown; // Reset and start the look cooldown timer
        Debug.Log("Look towards sound cooldown reset.");
    }
}
