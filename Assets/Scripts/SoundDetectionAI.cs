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
    private bool investigationStopped = false;

    public float investigationSpeed = 2.5f; // Speed for investigating
    public float lookTowardsSoundSpeed = 2.0f; // Speed for look towards sound and move
    public float accelerationDuration = 3.0f; // Duration for speed acceleration

    public float reachRadius = 3.0f;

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
        // Check if the player is in the cone or chase range
        if (slasherAI.IsPlayerInCone() || slasherAI.IsPlayerInChaseRange())
        {
            slasherAI.IsChasing = true;
            agent.SetDestination(slasherAI.player.position);
        }

        if (slasherAI.CurrentState == HashSlingingSlasherAI.AIState.Investigating && investigationStarted)
        {
            float timeLeft = investigationEndTime - Time.time;
            if (timeLeft <= 0)
            {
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
            }
        }

        if (isLookTowardsSoundCooldownActive && slasherAI.CurrentState != HashSlingingSlasherAI.AIState.Investigating)
        {
            float lookCooldownTimeLeft = lookTowardsSoundCooldownEndTime - Time.time;
            if (lookCooldownTimeLeft <= 0)
            {
                isLookTowardsSoundCooldownActive = false;
            }

            lookCooldownTimer = lookCooldownTimeLeft; // Update the timer in the inspector
        }

        // Ensure the AI stops looking around when moving
        if (agent.velocity != Vector3.zero)
        {
            animator.SetBool("isLookingAround", false);
            if (!slasherAI.IsChasing)
                animator.SetBool("isWalking", true);
        }
        else if (agent.velocity == Vector3.zero && slasherAI.CurrentState == HashSlingingSlasherAI.AIState.Investigating)
        {
            if (!animator.GetBool("isLookingAround")) // Prevent flickering between states
            {
                animator.SetBool("isWalking", false);
                animator.SetBool("isLookingAround", true);
            }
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

        NavMeshHit navMeshHit;
        if (NavMesh.SamplePosition(soundPosition, out navMeshHit, radius, NavMesh.AllAreas))
        {
            soundPosition = navMeshHit.position; // Use the closest NavMesh point to the sound position
        }
        else
        {
            Debug.LogError("Could not find a valid position on the NavMesh close to the sound position.");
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
//            Debug.Log("Look towards sound cooldown is active, skipping look towards sound and move.");
            return;
        }

        if (Time.time < lastSoundResponseTime + currentCooldown)
        {
          //  Debug.Log("Sound response is still in cooldown, skipping response.");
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
        if (currentInvestigationCoroutine != null)
        {
            Debug.LogWarning("Investigation already running. Exiting.");
            yield break;
        }

        currentInvestigationCoroutine = StartCoroutine(InvestigateSoundCoroutine());
        yield return currentInvestigationCoroutine;
        currentInvestigationCoroutine = null;
    }

    private IEnumerator InvestigateSoundCoroutine()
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

        investigationStopped = false;  // Reset the investigationStopped flag at the start

        // Immediately set the destination before starting the acceleration
        agent.SetDestination(lastHeardSoundPosition);
        Debug.Log($"Agent is heading towards the sound position at {lastHeardSoundPosition}.");

        // Start walking animation immediately
        slasherAI.SetAnimatorState("isWalking", true);
        slasherAI.SetAnimatorState("isLookingAround", false); // Ensure looking around is false while moving

        // Accelerate to investigation speed while already moving
        yield return StartCoroutine(AccelerateAgentSpeed(investigationSpeed, accelerationDuration));

        float maxTravelTime = 10.0f; // Maximum time allowed for the agent to reach the destination
        float startTime = Time.time;

        while (true)
        {
            if (slasherAI.IsChasing || slasherAI.IsPlayerInCone() || slasherAI.IsPlayerInChaseRange())
            {
                slasherAI.IsChasing = true;
                agent.SetDestination(slasherAI.player.position); // Set destination towards the player
                yield break;
            }

            if (Time.time - startTime > maxTravelTime || !agent.pathPending && agent.remainingDistance <= reachRadius)
            {
                // Break if it takes too long to reach the position or the agent is within the reach radius
                break;
            }

            yield return null;
        }

        Debug.Log("Reached or timed out trying to reach the sound position.");

        // Ensure the AI has completely stopped moving before looking around
        while (agent.velocity != Vector3.zero)
        {
            yield return null;
        }

        Debug.Log("Agent stopped moving, starting to look around.");

        // Now play the looking around animation
        float lookAroundDuration = Random.Range(minLookAroundDuration, maxLookAroundDuration);
        slasherAI.SetAnimatorState("isLookingAround", true);
        slasherAI.SetAnimatorState("isWalking", false);
        Debug.Log($"Looking around for {lookAroundDuration} seconds.");
        yield return new WaitForSeconds(lookAroundDuration);
        slasherAI.SetAnimatorState("isLookingAround", false);

        Debug.Log("Finished investigating, returning to wandering.");

        slasherAI.TransitionToState(HashSlingingSlasherAI.AIState.Searching);
        StopInvestigation();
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

        // Set the cooldown before moving towards the sound
        isLookTowardsSoundCooldownActive = true;
        lookTowardsSoundCooldownEndTime = Time.time + lookTowardsSoundCooldown;

        NavMeshHit hit;
        if (NavMesh.SamplePosition(soundPosition, out hit, 2.0f, NavMesh.AllAreas))
        {
            Vector3 targetPosition = hit.position;

            // Immediately set the destination and start moving
            agent.SetDestination(targetPosition);
            slasherAI.SetAnimatorState("isWalking", true);
            slasherAI.SetAnimatorState("isLookingAround", false); // Ensure looking around is false while moving
            Debug.Log($"Moving towards sound position at {targetPosition}.");

            // Accelerate to move speed while already moving
            yield return StartCoroutine(AccelerateAgentSpeed(lookTowardsSoundSpeed, accelerationDuration));

            float pathCalculationTimeout = 5.0f;
            float pathCalculationStartTime = Time.time;

            while (agent.pathPending || Vector3.Distance(agent.transform.position, targetPosition) > reachRadius)
            {
                if (slasherAI.IsChasing || slasherAI.IsPlayerInCone() || slasherAI.IsPlayerInChaseRange())
                {
                    slasherAI.IsChasing = true;
                    agent.SetDestination(slasherAI.player.position); // Set destination towards the player
                    yield break;
                }

                if (Vector3.Distance(agent.transform.position, targetPosition) <= reachRadius) // Close enough to the target position
                {
                    break; // Continue with the next step
                }

                if (Time.time - pathCalculationStartTime > pathCalculationTimeout)
                {
                    agent.SetDestination(targetPosition);
                    pathCalculationStartTime = Time.time;
                }

                if (slasherAI.doorInteraction.WasDoorOpened)
                {
                   // RecalculatePath(targetPosition);
                    slasherAI.doorInteraction.ResetDoorOpenedFlag();
                    Debug.Log("Door opened, recalculating path.");
                }

                yield return null;
            }

            // Ensure the AI has completely stopped moving before looking around
            while (agent.velocity != Vector3.zero)
            {
                yield return null;
            }

            animator.SetBool("isWalking", false);
            Debug.Log("Reached target position in LookTowardsSoundAndMove coroutine.");

            // Now play the looking around animation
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

    private IEnumerator AccelerateAgentSpeed(float targetSpeed, float duration)
    {
        float initialSpeed = slasherAI.patrolSpeed;
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            agent.isStopped = false;
            agent.speed = Mathf.Lerp(initialSpeed, targetSpeed, elapsedTime / duration);
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        agent.speed = targetSpeed;
    }

    private void StopCurrentInvestigationCoroutine()
    {
        if (currentInvestigationCoroutine != null)
        {
            StopCoroutine(currentInvestigationCoroutine);
            currentInvestigationCoroutine = null;
        }
    }

    private void StopInvestigation()
    {
        if (investigationStopped) return; // If already stopped, exit

        investigationStopped = true; // Set the flag to true
        slasherAI.TransitionToState(HashSlingingSlasherAI.AIState.Searching);
        StopCurrentInvestigationCoroutine();
        agent.isStopped = false;
        animator.SetBool("isWalking", false);
        animator.SetBool("isLookingAround", false);
        animator.SetBool("isRunning", false);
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
