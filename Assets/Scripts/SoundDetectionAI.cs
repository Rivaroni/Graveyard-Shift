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

        // Handle alert level 2 immediately, bypassing cooldown
    // ====== ALERT LEVEL 2 CHANGES BELOW ======
   if (alertLevel >= 2f)
    {
        float distance = Vector3.Distance(transform.position, soundPosition);

        if (distance <= chaseBehavior.loseSightRange + alertChaseOffset)
        {
            if (!slasherAI.IsChasing)
            {
                lastHeardSoundPosition = soundPosition;

                // 1) Stop any old investigations or arrival checks
                StopCurrentInvestigationCoroutine();
                StopCurrentArrivalCheck();
                wanderBehavior.StopWandering();

                // 2) Ensure the agent is free to move
                agent.isStopped = false;

                // 3) Switch to Investigating
                slasherAI.TransitionToState(HashSlingingSlasherAI.AIState.Investigating);

                // 4) Set speed to fast walk, set destination
                float fastWalkSpeed = 4.5f; 
                agent.speed = fastWalkSpeed;
                agent.SetDestination(lastHeardSoundPosition);

                // 5) Start new arrival check
                arrivalCheckCoroutine = StartCoroutine(CheckArrivalAtLastKnownPosition());

                // 6) Animator states
                animator.SetBool("isRunning", false);
                animator.SetBool("isWalking", true);
                animator.SetBool("isLookingAround", false);

                Debug.Log("Heard sprinting. Updating to Investigating at faster walk speed.");
            }
            else
            {
                // Already chasing or higher priority
                lastHeardSoundPosition = soundPosition;
                agent.isStopped = false;
                agent.SetDestination(lastHeardSoundPosition);
            }
        }
        else
        {
            Debug.Log("Sound at alert level 2 is outside chase range. Doing nothing.");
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
