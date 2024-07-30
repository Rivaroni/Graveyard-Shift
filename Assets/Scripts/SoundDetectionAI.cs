using UnityEngine;
using System.Collections;
using UnityEngine.AI;
using System.Collections.Generic;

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
    public float minLookAroundDuration = 1.0f;
    public float maxLookAroundDuration = 3.0f;

    private float investigationEndTime;
    private bool isCooldownActive = false;
    private float cooldownEndTime;

    private bool isLookTowardsSoundCooldownActive = false;
    public float lookTowardsSoundCooldown = 10f;
    public float lookCooldownTimer; // Public property to display cooldown timer in the inspector
    private float lookTowardsSoundCooldownEndTime;

    private ChaseBehavior chaseBehavior;
    private Coroutine currentInvestigationCoroutine;
    private bool investigationStarted = false;
    private WanderBehavior wanderBehavior; // Reference to the WanderBehavior

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        chaseBehavior = GetComponent<ChaseBehavior>();
        slasherAI = GetComponent<HashSlingingSlasherAI>();
        wanderBehavior = GetComponent<WanderBehavior>(); // Initialize WanderBehavior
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
        if (slasherAI.CurrentState == HashSlingingSlasherAI.AIState.Investigating && investigationStarted)
        {
            float timeLeft = investigationEndTime - Time.time;
            if (timeLeft <= 0)
            {
                Debug.Log("Investigation time is up, stopping investigation.");
                StopInvestigation();
            }
        }

        if (isCooldownActive)
        {
            float cooldownTimeLeft = cooldownEndTime - Time.time;

            if (cooldownTimeLeft <= 0)
            {
                isCooldownActive = false;
                currentCooldown = initialSoundResponseCooldown;
               // Debug.Log("Cooldown period is over. Ready to respond to new sounds.");
            }
        }

        if (isLookTowardsSoundCooldownActive && slasherAI.CurrentState != HashSlingingSlasherAI.AIState.Investigating)
        {
            float lookCooldownTimeLeft = lookTowardsSoundCooldownEndTime - Time.time;

            if (lookCooldownTimeLeft <= 0)
            {
                isLookTowardsSoundCooldownActive = false;
               // Debug.Log("Look towards sound cooldown period is over.");
            }

            lookCooldownTimer = lookCooldownTimeLeft; // Update the timer in the inspector
        }
    }

    public void OnSoundHeard(Vector3 soundPosition, float radius, float alertLevel)
    {
        if (!gameObject.activeInHierarchy || !agent.isOnNavMesh || ScaryEventManager.isScaryEventActive)
        {
            return;
        }

        if (slasherAI.IsChasing)
        {
            StopCurrentInvestigationCoroutine(); // Stop any ongoing investigation coroutine
            return;
        }

        float distanceToSound = Vector3.Distance(transform.position, soundPosition);
        if (distanceToSound > radius)
        {
            return;
        }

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
                ResetLookCooldown();
                StopCurrentInvestigationCoroutine(); // Stop any ongoing investigation coroutine
                Debug.Log("High alert level, starting chase.");
            }
            return;
        }

        if (isLookTowardsSoundCooldownActive)
        {
            return;
        }

        if (Time.time < lastSoundResponseTime + currentCooldown)
        {
            return;
        }

        if (alertLevel >= 1.5f)
        {
            lastSoundResponseTime = Time.time;
            currentCooldown += cooldownIncreaseFactor;
            lastHeardSoundPosition = soundPosition;
            animator.SetBool("isRunning", true);
            animator.SetBool("isWalking", false);
            Debug.Log("Alert level >= 1.5, investigating sound.");

            StopCurrentInvestigationCoroutine();
            wanderBehavior.StopWandering();
            slasherAI.TransitionToState(HashSlingingSlasherAI.AIState.Investigating);

            StartCoroutine(InvestigateSound());
        }
        else if (alertLevel >= 1f && slasherAI.CurrentState != HashSlingingSlasherAI.AIState.Investigating)
        {
            lastHeardSoundPosition = soundPosition;
            Debug.Log("Alert level >= 1, moving towards sound.");

            if (!isLookTowardsSoundCooldownActive)
            {
                StopCurrentInvestigationCoroutine();
                wanderBehavior.StopWandering();
                slasherAI.TransitionToState(HashSlingingSlasherAI.AIState.Investigating);

                StartCoroutine(LookTowardsSoundAndMove(soundPosition));
            }
        }
    }

    private IEnumerator LookTowardsSoundAndMove(Vector3 soundPosition)
    {
        Debug.Log("Started LookTowardsSoundAndMove coroutine.");

        if (!agent.isOnNavMesh)
        {
            Debug.LogError("NavMeshAgent is not on a NavMesh.");
            yield break;
        }

        if (slasherAI.IsChasing)
        {
            StopInvestigation();
            yield break;
        }

        isLookTowardsSoundCooldownActive = true;
        lookTowardsSoundCooldownEndTime = Time.time + lookTowardsSoundCooldown;

        // Find the closest point on the NavMesh to the sound position and set the agent's destination
        NavMeshHit hit;
        if (NavMesh.SamplePosition(soundPosition, out hit, 2.0f, NavMesh.AllAreas))
        {
            Vector3 targetPosition = hit.position;
            agent.speed = 3.0f;
            agent.SetDestination(targetPosition);
            animator.SetBool("isWalking", true);
            Debug.Log($"Moving towards sound position at {targetPosition}.");

            float pathCalculationTimeout = 5.0f;
            float pathCalculationStartTime = Time.time;

            while (agent.pathPending || Vector3.Distance(agent.transform.position, targetPosition) > 2.5f)
            {
                if (slasherAI.IsChasing)
                {
                    Debug.Log("Player spotted during move, starting chase.");
                    yield break;
                }

                if (Time.time - pathCalculationStartTime > pathCalculationTimeout)
                {
                    agent.SetDestination(targetPosition);
                    pathCalculationStartTime = Time.time;
                }

                if (slasherAI.doorInteraction.WasDoorOpened)
                {
                    RecalculatePath(targetPosition);
                    slasherAI.doorInteraction.ResetDoorOpenedFlag();
                    Debug.Log("Door opened, recalculating path.");
                }

                yield return null;
            }

            animator.SetBool("isWalking", false);
            Debug.Log("Reached target position in LookTowardsSoundAndMove coroutine.");

            // Look around for a random duration
            float lookAroundDuration = Random.Range(minLookAroundDuration, maxLookAroundDuration);
            slasherAI.SetAnimatorState("isLookingAround", true);
            Debug.Log($"Looking around for {lookAroundDuration} seconds.");
            yield return new WaitForSeconds(lookAroundDuration);
            slasherAI.SetAnimatorState("isLookingAround", false);

            slasherAI.TransitionToState(HashSlingingSlasherAI.AIState.Searching);
        }
        else
        {
            Debug.LogError("Could not find a valid position on the NavMesh close to the sound position.");
        }
    }


    private Vector3 GetRandomPointAround(Vector3 origin, float radius, Vector3 lastPoint)
    {
        Vector3 randomPoint;
        float edgeOffset = 1.0f;

        for (int i = 0; i < 30; i++)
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

        if (slasherAI.IsChasing)
        {
            StopInvestigation();
            yield break;
        }

        agent.speed = 3.0f;
        slasherAI.SetAnimatorState("isWalking", true);
        slasherAI.SetAnimatorState("isRunning", false);

        // Find the closest point on the NavMesh to the current position and warp the agent there
        NavMeshHit hit;
        if (NavMesh.SamplePosition(transform.position, out hit, 2.0f, NavMesh.AllAreas))
        {
            agent.Warp(hit.position);
        }
        else
        {
            Debug.LogError("Could not find a valid position on the NavMesh close to the current position.");
            yield break;
        }

        agent.SetDestination(lastHeardSoundPosition);

        bool reachedDestination = false;
        Vector3 lastPosition = transform.position;
        float stuckCheckInterval = 3f;
        float stuckDistanceThreshold = 0.05f;
        float nextStuckCheckTime = Time.time + stuckCheckInterval;

        while (!reachedDestination)
        {
            slasherAI.CheckForPlayer();

            if (slasherAI.IsChasing)
            {
                Debug.Log("Player spotted during move, starting chase.");
                yield break;
            }

            if (slasherAI.doorInteraction.WasDoorOpened)
            {
                slasherAI.doorInteraction.ResetDoorOpenedFlag();
                Debug.Log("Door opened, recalculating path.");
            }

            if (!agent.pathPending && Vector3.Distance(agent.transform.position, lastHeardSoundPosition) <= 5.0f && agent.hasPath && agent.velocity.sqrMagnitude != 0f)
            {
                Debug.Log($"Turning reachDestination to true AI is close to sound pos at {lastHeardSoundPosition}, current position: {agent.transform.position}");
                reachedDestination = true;
            }

            if (Time.time >= nextStuckCheckTime)
            {
                if (Vector3.Distance(transform.position, lastPosition) < stuckDistanceThreshold)
                {
                    if (NavMesh.SamplePosition(transform.position, out hit, 2.0f, NavMesh.AllAreas))
                    {
                        agent.Warp(hit.position);
                    }
                    else
                    {
                        Debug.LogError("Could not find a valid position on the NavMesh close to the current position.");
                        yield break;
                    }
                    Debug.Log("AI is stuck, recalculating path.");
                    RecalculatePath(lastHeardSoundPosition);
                    lastPosition = transform.position;
                }
                nextStuckCheckTime = Time.time + stuckCheckInterval;
            }

            lastPosition = transform.position;
            yield return null;
        }

        if (reachedDestination)
        {
            Debug.Log("Reached the sound position.");

            yield return new WaitForSeconds(0.1f);

            float investigationDuration = Random.Range(minInvestigationDuration, maxInvestigationDuration);
            investigationEndTime = Time.time + investigationDuration;
            investigationStarted = true;

            float lookAroundDuration = Random.Range(minLookAroundDuration, maxLookAroundDuration);
            slasherAI.SetAnimatorState("isLookingAround", true);
            slasherAI.SetAnimatorState("isWalking", false);
            Debug.Log($"Looking around for {lookAroundDuration} seconds.");
            yield return new WaitForSeconds(lookAroundDuration);
            slasherAI.SetAnimatorState("isLookingAround", false);
            slasherAI.SetAnimatorState("isWalking", true);

            Debug.Log("Investigation started. Duration: " + investigationDuration + " seconds.");

            while (Time.time < investigationEndTime && agent.isOnNavMesh && slasherAI.CurrentState == HashSlingingSlasherAI.AIState.Investigating)
            {
                if (!gameObject.activeInHierarchy)
                {
                    Debug.Log("Slasher despawned during investigation, stopping investigation.");
                    StopInvestigation();
                    yield break;
                }

                Debug.Log("Investigating. Time left: " + (investigationEndTime - Time.time) + " seconds.");

                Vector3 wanderTarget = GetRandomPointAround(lastHeardSoundPosition, wanderRadius, lastHeardSoundPosition);

                agent.SetDestination(wanderTarget);
                Debug.Log($"Set new wander target to {wanderTarget}");

                float pathCalculationTimeout = 2.0f;
                float pathCalculationStartTime = Time.time;

                while (agent.pathPending || agent.remainingDistance > 0.5f)
                {
                    slasherAI.CheckForPlayer();

                    if (slasherAI.IsChasing)
                    {
                        Debug.Log("Player spotted during move, starting chase.");
                        yield break;
                    }

                    if (Time.time - pathCalculationStartTime > pathCalculationTimeout)
                    {
                        agent.SetDestination(wanderTarget);
                        pathCalculationStartTime = Time.time;
                    }

                    if (slasherAI.doorInteraction.WasDoorOpened)
                    {
                        RecalculatePath(wanderTarget);
                        slasherAI.doorInteraction.ResetDoorOpenedFlag();
                        Debug.Log("Door opened, recalculating path.");
                    }

                    if (Time.time >= nextStuckCheckTime)
                    {
                        if (Vector3.Distance(transform.position, lastPosition) < stuckDistanceThreshold)
                        {
                            Debug.Log("AI is stuck, recalculating path.");
                            RecalculatePath(wanderTarget);
                            lastPosition = transform.position;
                        }
                        nextStuckCheckTime = Time.time + stuckCheckInterval;
                    }

                    lastPosition = transform.position;
                    yield return null;
                }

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
        else
        {
            Debug.Log("Did not reach the sound position due to interruption.");
        }
    }


    private IEnumerator WanderAroundPoint(Vector3 centerPoint, float radius)
    {
        Debug.Log("Started WanderAroundPoint coroutine.");

        Vector3 lastWanderPoint = Vector3.zero;
        float closeEnoughDistance = 2.0f;

        while (slasherAI.CurrentState == HashSlingingSlasherAI.AIState.Investigating && agent.isOnNavMesh)
        {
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

            float pathCalculationTimeout = 5.0f;
            float pathCalculationStartTime = Time.time;

            while (agent.pathPending || (agent.isOnNavMesh && agent.remainingDistance > closeEnoughDistance))
            {
                slasherAI.CheckForPlayer();
                slasherAI.doorInteraction.CheckForDoors();

                if (slasherAI.doorInteraction.WasDoorOpened)
                {
                    RecalculatePath(wanderTarget);
                    slasherAI.doorInteraction.ResetDoorOpenedFlag();
                    Debug.Log("Door opened, recalculating path.");
                }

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

                if (!gameObject.activeInHierarchy)
                {
                    Debug.Log("Slasher despawned during wandering, stopping investigation.");
                    StopInvestigation();
                    yield break;
                }

                yield return null;
            }

            agent.isStopped = true;
            slasherAI.SetAnimatorState("isWalking", false);
            slasherAI.SetAnimatorState("isLookingAround", true);
            Debug.Log("Reached wander point, looking around.");

            float lookAroundDuration = Random.Range(minLookAroundDuration, maxLookAroundDuration);
            yield return new WaitForSeconds(lookAroundDuration);

            slasherAI.SetAnimatorState("isLookingAround", false);
            agent.isStopped = false;
            slasherAI.SetAnimatorState("isWalking", true);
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
        investigationStarted = false;
        Debug.Log("Finished investigating sound, stopping all coroutines.");
        StartCooldown();
    }


    private void StartCooldown()
    {
        isCooldownActive = true;
        cooldownEndTime = Time.time + currentCooldown;
        if (slasherAI.CurrentState != HashSlingingSlasherAI.AIState.Investigating)
        {
            ResetLookCooldown();
        }
    }

    private void RecalculatePath(Vector3 destination)
    {
        List<Vector3> potentialDestinations = FindNavMeshPointsAround(destination, 2.0f, 5);

        foreach (var point in potentialDestinations)
        {
            NavMeshPath path = new NavMeshPath();
            agent.CalculatePath(point, path);
            if (path.status == NavMeshPathStatus.PathComplete)
            {
                agent.SetPath(path);
                Debug.Log($"Recalculated path to point: {point}");
                return;
            }
        }

        Debug.LogError("Failed to recalculate path to any nearby point.");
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
        lookCooldownTimer = lookTowardsSoundCooldown;
        Debug.Log("Look towards sound cooldown reset.");
    }

    private List<Vector3> FindNavMeshPointsAround(Vector3 origin, float radius, int numberOfPoints)
    {
        List<Vector3> validPoints = new List<Vector3>();

        for (int i = 0; i < numberOfPoints; i++)
        {
            Vector3 randomPoint = new Vector3(
                Random.Range(origin.x - radius, origin.x + radius),
                origin.y,
                Random.Range(origin.z - radius, origin.z + radius)
            );

            NavMeshHit hit;
            if (NavMesh.SamplePosition(randomPoint, out hit, radius, NavMesh.AllAreas))
            {
                validPoints.Add(hit.position);
            }
        }

        return validPoints;
    }

}
