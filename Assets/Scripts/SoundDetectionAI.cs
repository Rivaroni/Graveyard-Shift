using UnityEngine;
using System.Collections;
using UnityEngine.AI;

public class SoundDetectionAI : MonoBehaviour
{
    private NavMeshAgent agent;
    private HashSlingingSlasherAI slasherAI;
    private Animator animator;

    private Vector3 lastHeardSoundPosition;
    public float cooldownDuration = 30f; // Set cooldown duration in the inspector
    private bool isCooldownActive = false;

    public float minInvestigationDuration = 5.0f;
    public float maxInvestigationDuration = 10.0f;
    public float wanderRadius = 5f; // Radius for wandering around the sound position
    public float minLookAroundDuration = 1.0f;
    public float maxLookAroundDuration = 3.0f;

    private ChaseBehavior chaseBehavior;
    private Coroutine currentInvestigationCoroutine;
    private WanderBehavior wanderBehavior; // Reference to the WanderBehavior
    private bool isInvestigationOrLookCoroutineRunning = false;
    private bool investigationStopped = false;

    public float investigationSpeed = 2.5f; // Speed for investigating
    public float lookTowardsSoundSpeed = 3.5f; // Speed for look towards sound and move
    public float accelerationDuration = 3.0f; // Duration for speed acceleration

    public float reachRadius = 3.0f;
    public float alertChaseOffset = 5.0f; // Offset added to the loseSightRange
    private Coroutine arrivalCheckCoroutine;

    // New variables for sprint investigation
    private bool isInvestigatingSprintSound = false;
    public float sprintInvestigationRadius = 8f; // How far around the sprint location to investigate

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        chaseBehavior = GetComponent<ChaseBehavior>();
        slasherAI = GetComponent<HashSlingingSlasherAI>();
        wanderBehavior = GetComponent<WanderBehavior>(); // Initialize WanderBehavior
        animator = GetComponent<Animator>();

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
            isInvestigatingSprintSound = false; // Stop sprint investigation when chasing
            agent.SetDestination(slasherAI.player.position);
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
            // Exit if the AI is inactive, not on NavMesh, or if a scary event is active
            return;
        }

        float distanceToSound = Vector3.Distance(transform.position, soundPosition);

        // Handle alert level 2 (sprinting) - only if AI is within the sound radius AND not already chasing
        if (alertLevel >= 2f)
        {
            // Ignore sprint sounds if already chasing the player
            if (slasherAI.IsChasing)
            {
                Debug.Log("Sprinting sound heard but AI is already chasing player. Ignoring sprint sound.");
                return;
            }

            // Only respond if the AI is within the actual sound radius
            if (distanceToSound <= radius)
            {
                // If already investigating a sprint sound, update the destination
                if (isInvestigatingSprintSound)
                {
//                    Debug.Log($"Updating sprint investigation destination to new location ({distanceToSound}/{radius}).");
                    lastHeardSoundPosition = soundPosition;
                    
                    // Update destination without stopping current investigation
                    agent.SetDestination(lastHeardSoundPosition);
                    
                    // Reset the arrival check coroutine with the new destination
                    StopCurrentArrivalCheck();
                    arrivalCheckCoroutine = StartCoroutine(CheckArrivalAtSprintLocation());
                }
                else
                {
                    Debug.Log($"Heard sprinting sound within radius ({distanceToSound}/{radius}). Starting sprint investigation.");
                    
                    lastHeardSoundPosition = soundPosition;
                    isInvestigatingSprintSound = true;

                    // Stop any old investigations or arrival checks
                    StopCurrentInvestigationCoroutine();
                    StopCurrentArrivalCheck();
                    wanderBehavior.StopWandering();

                    // Ensure the agent is free to move
                    agent.isStopped = false;

                    // Switch to Investigating
                    slasherAI.TransitionToState(HashSlingingSlasherAI.AIState.Investigating);

                    // Set speed to fast walk for sprint investigation
                    float sprintInvestigationSpeed = 5.5f; // Faster speed for sprint investigation
                    agent.speed = sprintInvestigationSpeed;
                    agent.SetDestination(lastHeardSoundPosition);

                    // Start new arrival check for sprint investigation
                    arrivalCheckCoroutine = StartCoroutine(CheckArrivalAtSprintLocation());

                    // Animator states
                    animator.SetBool("isRunning", false);
                    animator.SetBool("isWalking", true);
                    animator.SetBool("isLookingAround", false);
                }
            }
            else
            {
                Debug.Log($"Sprinting sound heard but outside radius ({distanceToSound}/{radius}). Ignoring.");
            }
            return;
        }

        // For other alert levels, check cooldown and if other conditions are met
        if (isCooldownActive || isInvestigationOrLookCoroutineRunning)
        {
            // Exit if the AI is in cooldown or another investigation/look-towards-sound is running
            return;
        }

        if (slasherAI.IsChasing)
        {
            StopCurrentInvestigationCoroutine(); // Stop any ongoing investigation coroutine
            return;
        }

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

        // Handle alert levels less than 2
        if (alertLevel >= 1.5f)
        {
            lastHeardSoundPosition = soundPosition;
            animator.SetBool("isRunning", false);
            animator.SetBool("isWalking", false);
            Debug.Log("Alert level >= 1.5, investigating sound.");

            StopCurrentInvestigationCoroutine();
            StopCurrentArrivalCheck();

             agent.isStopped = false;
            wanderBehavior.StopWandering();
            slasherAI.TransitionToState(HashSlingingSlasherAI.AIState.Investigating);

            StartCoroutine(InvestigateSound());
        }
        else if (alertLevel >= 1f && slasherAI.CurrentState != HashSlingingSlasherAI.AIState.Investigating)
        {
            lastHeardSoundPosition = soundPosition;
            Debug.Log("Alert level >= 1, moving towards sound.");

            if (!isInvestigationOrLookCoroutineRunning)
            {
                StopCurrentInvestigationCoroutine();
                wanderBehavior.StopWandering();
                slasherAI.TransitionToState(HashSlingingSlasherAI.AIState.Investigating);

                StartCoroutine(LookTowardsSoundAndMove(soundPosition));
            }
        }
    }

    private IEnumerator CheckArrivalAtSprintLocation()
    {
        while (isInvestigatingSprintSound)
        {
            if (slasherAI.IsChasing) 
            {
                isInvestigatingSprintSound = false;
                yield break;
            }

            if (!agent.pathPending && agent.remainingDistance <= reachRadius)
            {
                Debug.Log("Arrived at sprint location. Starting area investigation.");
                yield return StartCoroutine(InvestigateSprintArea());
                isInvestigatingSprintSound = false;
                yield break;
            }
            yield return null;
        }
    }

    private IEnumerator InvestigateSprintArea()
    {
        Debug.Log("Starting sprint area investigation.");
        
        // Look around at the initial location
        agent.isStopped = true;
        float lookAroundDuration = Random.Range(minLookAroundDuration, maxLookAroundDuration);
        
        if(slasherAI.PowerOutageEventManager.isPowerOutageActive)
        {
            lookAroundDuration -= 1.5f;
        }

        slasherAI.SetAnimatorState("isLookingAround", true);
        slasherAI.SetAnimatorState("isWalking", false);
        yield return new WaitForSeconds(lookAroundDuration);
        slasherAI.SetAnimatorState("isLookingAround", false);

        // Investigate 2-3 random points around the sprint location
        int investigationPoints = Random.Range(2, 4);
        
        for (int i = 0; i < investigationPoints; i++)
        {
            if (slasherAI.IsChasing || slasherAI.IsPlayerInCone() || slasherAI.IsPlayerInChaseRange())
            {
                slasherAI.IsChasing = true;
                agent.SetDestination(slasherAI.player.position);
                yield break;
            }

            // Generate a random point around the sprint location
            Vector3 randomDirection = Random.insideUnitSphere * sprintInvestigationRadius;
            randomDirection.y = 0; // Keep on the same Y level
            Vector3 targetPoint = lastHeardSoundPosition + randomDirection;

            // Find a valid NavMesh position
            NavMeshHit hit;
            if (NavMesh.SamplePosition(targetPoint, out hit, sprintInvestigationRadius, NavMesh.AllAreas))
            {
                agent.isStopped = false;
                agent.SetDestination(hit.position);
                slasherAI.SetAnimatorState("isWalking", true);
                slasherAI.SetAnimatorState("isLookingAround", false);

                Debug.Log($"Moving to investigation point {i + 1}/{investigationPoints}");

                // Wait until we reach the point or timeout
                float startTime = Time.time;
                float maxTravelTime = 10f;

                while (agent.pathPending || agent.remainingDistance > reachRadius)
                {
                    if (slasherAI.IsChasing || slasherAI.IsPlayerInCone() || slasherAI.IsPlayerInChaseRange())
                    {
                        slasherAI.IsChasing = true;
                        agent.SetDestination(slasherAI.player.position);
                        yield break;
                    }

                    if (Time.time - startTime > maxTravelTime)
                        break;

                    yield return null;
                }

                // Wait for agent to stop moving
                while (agent.velocity.magnitude > 0.1f)
                {
                    yield return null;
                }

                // Look around at this point
                agent.isStopped = true;
                float shortLookDuration = Random.Range(1f, 2f);
                
                if(slasherAI.PowerOutageEventManager.isPowerOutageActive)
                {
                    shortLookDuration -= 0.5f;
                }

                slasherAI.SetAnimatorState("isLookingAround", true);
                slasherAI.SetAnimatorState("isWalking", false);
                yield return new WaitForSeconds(shortLookDuration);
                slasherAI.SetAnimatorState("isLookingAround", false);
            }
        }

        Debug.Log("Finished investigating sprint area. Returning to normal behavior.");
        slasherAI.TransitionToState(HashSlingingSlasherAI.AIState.Searching);
        agent.isStopped = false;
        
        // Start a brief cooldown for sprint investigations
        StartCooldown();
    }

    private IEnumerator InvestigateSound()
    {
        if (currentInvestigationCoroutine != null)
        {
            Debug.LogWarning("investigation already running. exiting.");
            yield break;
        }

        currentInvestigationCoroutine = StartCoroutine(InvestigateSoundCoroutine());
        yield return currentInvestigationCoroutine;
        currentInvestigationCoroutine = null;
    }

    private IEnumerator InvestigateSoundCoroutine()
    {
        Debug.Log("started InvestigateSound coroutine.");

        isInvestigationOrLookCoroutineRunning = true;
        investigationStopped = false;

        if (!gameObject.activeInHierarchy || !agent.isOnNavMesh)
        {
            Debug.Log("agent is inactive or not on NavMesh, stopping investigation.");
            yield break;
        }

        if (slasherAI.IsChasing)
        {
            StopInvestigation();
            yield break;
        }

        // Immediately set the destination before starting the acceleration
        agent.SetDestination(lastHeardSoundPosition);
    //    Debug.Log($"Agent is heading towards the sound position at {lastHeardSoundPosition}.");

        // Start walking animation immediately
        slasherAI.SetAnimatorState("isWalking", true);
        slasherAI.SetAnimatorState("isLookingAround", false); // Ensure looking around is false while moving

        // Accelerate to investigation speed while already moving
        yield return StartCoroutine(AccelerateAgentSpeed(investigationSpeed, accelerationDuration));

        float maxTravelTime = 15.0f; // Maximum time allowed for the agent to reach the destination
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

      //  Debug.Log("Reached or timed out trying to reach the sound position.");

        // Ensure the AI has completely stopped moving before looking around
        while (agent.velocity != Vector3.zero)
        {
            yield return null;
        }

      //  Debug.Log("Agent stopped moving, starting to look around.");

        // Now play the looking around animation
        float lookAroundDuration = Random.Range(minLookAroundDuration, maxLookAroundDuration);

        if(slasherAI.PowerOutageEventManager.isPowerOutageActive)
        {
            lookAroundDuration -= 1.5f;
        }

        slasherAI.SetAnimatorState("isLookingAround", true);
        slasherAI.SetAnimatorState("isWalking", false);
        Debug.Log($"Looking around for {lookAroundDuration} seconds.");
        yield return new WaitForSeconds(lookAroundDuration);
        slasherAI.SetAnimatorState("isLookingAround", false);

       // Debug.Log("Finished investigating, returning to wandering.");

        slasherAI.TransitionToState(HashSlingingSlasherAI.AIState.Searching);
        StopInvestigation(); // Cooldown will be triggered here
    }

    private IEnumerator LookTowardsSoundAndMove(Vector3 soundPosition)
    {
        Debug.Log("Started LookTowardsSoundAndMove coroutine.");
        isInvestigationOrLookCoroutineRunning = true;
        investigationStopped = false;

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

        NavMeshHit hit;
        if (NavMesh.SamplePosition(soundPosition, out hit, 2.0f, NavMesh.AllAreas))
        {
            Vector3 targetPosition = hit.position;

            // Immediately set the destination and start moving
            agent.SetDestination(targetPosition);
            slasherAI.SetAnimatorState("isWalking", true);
            slasherAI.SetAnimatorState("isLookingAround", false); // Ensure looking around is false while moving
           // Debug.Log($"Moving towards sound position at {targetPosition}.");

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

                yield return null;
            }

            // Ensure the AI has completely stopped moving before looking around
            while (agent.velocity != Vector3.zero)
            {
                yield return null;
            }

            animator.SetBool("isWalking", false);
          //  Debug.Log("Reached target position in LookTowardsSoundAndMove coroutine.");

            // Now play the looking around animation
            float lookAroundDuration = Random.Range(minLookAroundDuration, maxLookAroundDuration);

            if(slasherAI.PowerOutageEventManager.isPowerOutageActive)
            {
                lookAroundDuration -= 1.5f;
            }

            slasherAI.SetAnimatorState("isLookingAround", true);
            Debug.Log($"Looking around for {lookAroundDuration} seconds.");
            yield return new WaitForSeconds(lookAroundDuration);
            slasherAI.SetAnimatorState("isLookingAround", false);

            slasherAI.TransitionToState(HashSlingingSlasherAI.AIState.Searching);
            StopInvestigation(); // Cooldown will be triggered here
        }
        else
        {
            Debug.LogError("Could not find a valid position on the NavMesh close to the sound position.");
        }
    }

    private IEnumerator AccelerateAgentSpeed(float targetSpeed, float duration)
    {
        float initialSpeed = slasherAI.patrolSpeed;
        if(slasherAI.PowerOutageEventManager.isPowerOutageActive)
        {
            initialSpeed = slasherAI.patrolSpeed * 2f;
            targetSpeed = 4f;
        }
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

    public void StopInvestigation(bool triggerCooldown = true)
    {
        if (investigationStopped) return; // If already stopped, exit

        investigationStopped = true; // Set the flag to true
        isInvestigationOrLookCoroutineRunning = false;
        isInvestigatingSprintSound = false; // Stop sprint investigation
        slasherAI.TransitionToState(HashSlingingSlasherAI.AIState.Searching);
        StopCurrentInvestigationCoroutine();
        agent.isStopped = false;
        animator.SetBool("isWalking", false);
        animator.SetBool("isLookingAround", false);
        animator.SetBool("isRunning", false);

        // Only call StartCooldown if triggerCooldown is true
        if (triggerCooldown)
        {
            StartCooldown();  
        }
    }

    public void StartCooldown()
    {
        Debug.Log("Starting cooldown...");
        isCooldownActive = true;
        StartCoroutine(CooldownCoroutine());
    }

    public void ResetCooldown()
    {
        isCooldownActive = false;
    }

    private IEnumerator CooldownCoroutine()
    {
        float newCooldownDuration = cooldownDuration;
        if(slasherAI.PowerOutageEventManager.isPowerOutageActive)
            newCooldownDuration = cooldownDuration - 12.0f;

        yield return new WaitForSeconds(newCooldownDuration);

        Debug.Log("Cooldown complete. AI can now respond to new sounds.");
        isCooldownActive = false;
    }

    private void StopCurrentArrivalCheck()
    {
        if (arrivalCheckCoroutine != null)
        {
            StopCoroutine(arrivalCheckCoroutine);
            arrivalCheckCoroutine = null;
        }
    }

    private IEnumerator CheckArrivalAtLastKnownPosition()
    {
        while (true)
        {
            if (slasherAI.IsChasing) yield break;

            if (!agent.pathPending && agent.remainingDistance <= reachRadius)
            {
                Debug.Log("Arrived at last known position. Setting agent.isStopped = true so it looks around.");
                agent.isStopped = true;
                investigationStopped = false;

                // Wait a bit so we actually "look around"
                yield return new WaitForSeconds(4f);

                // Then finalize
                StopInvestigation(false);
                yield break;
            }
            yield return null;
        }
    }
}