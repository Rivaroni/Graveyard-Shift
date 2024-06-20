using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using DG.Tweening;

public class HashSlingingSlasherAI : MonoBehaviour
{
    public float minSearchDuration = 2.0f; // Minimum time spent at each search point
    public float maxSearchDuration = 5.0f; // Maximum time spent at each search point
    public float chaseRange = 10f;
    public float loseSightRange = 15f;
    public float patrolSpeed = 3.5f;
    public float chaseSpeed = 5.5f;
    public float minWanderDuration = 1.0f; // Minimum time spent wandering at each point
    public float maxWanderDuration = 3.0f; // Maximum time spent wandering at each point
    public float minTimeBetweenWanderPoints = 0.5f; // Minimum time between finding new wander points
    public float maxTimeBetweenWanderPoints = 1.5f; // Maximum time between finding new wander points

    // Cone detection parameters
    public float coneAngle = 45f; // Field of view angle
    public float coneRange = 10f; // Range of the cone
    public Vector3 conePosition;
    public Vector3 coneRotation;

    private NavMeshAgent agent;
    private Transform player;
    private bool isChasing = false;
    private bool isSearching = false;
    private WanderArea currentWanderArea;
    private DoorInteractionAI doorInteraction; // Reference to the DoorInteraction component
    private WanderAreaManager wanderAreaManager; // Reference to the WanderAreaManager
    private Animator animator; // Reference to the Animator component

    private PlayerHide playerHide; // Reference to the PlayerHide component
    private JumpscareHandler jumpscareHandler; // Reference to the JumpscareHandler component
    public float hideCheckRadius = 5f; // New radius to check if player is hidden and safe

    private Vector3 lastHeardSoundPosition;
    private float lastHeardAlertLevel;
    private bool investigatingSound = false;
    private int soundCount = 0;
    private float lastSoundTime = 0f;
    private int soundsToInvestigate;
    public float investigationRange = 20f; // Maximum range for investigating sounds
    public int minSoundsToInvestigate = 2; // Minimum number of sounds needed to trigger an investigation
    public int maxSoundsToInvestigate = 5; // Maximum number of sounds needed to trigger an investigation
    public float soundResetTime = 5f; // Time after which sound count is reset
    private float lastSoundResponseTime = -Mathf.Infinity;
    public float soundResponseCooldownMin = 30f; // Minimum cooldown time in seconds
    public float soundResponseCooldownMax = 45f; // Maximum cooldown time in seconds

    public float edgeOffset = 5.0f; // Distance away from the edges


    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        player = GameObject.FindGameObjectWithTag("Player").transform;
        doorInteraction = GetComponent<DoorInteractionAI>(); // Get the DoorInteraction component
        wanderAreaManager = GameObject.FindObjectOfType<WanderAreaManager>(); // Get the WanderAreaManager in the scene
        animator = GetComponent<Animator>(); // Get the Animator component
        playerHide = player.GetComponent<PlayerHide>(); // Get the PlayerHide component from the player
        jumpscareHandler = GetComponent<JumpscareHandler>(); // Get the JumpscareHandler component

        if (agent.isOnNavMesh)
        {
            StartCoroutine(SearchRoutine());
        }
        else
        {
            Debug.LogError("NavMeshAgent is not on a NavMesh at Start.");
        }

        if (SoundEventSystem.Instance != null)
        {
            SoundEventSystem.Instance.OnSoundGenerated += OnSoundHeard;
        }

        soundsToInvestigate = Random.Range(minSoundsToInvestigate, maxSoundsToInvestigate);

    }

    void OnDestroy()
    {
        if (SoundEventSystem.Instance != null)
        {
            SoundEventSystem.Instance.OnSoundGenerated -= OnSoundHeard; // Unsubscribe from sound events
        }
    }


    void Update()
    {
        if (agent.isOnNavMesh)
        {
            if (isChasing)
            {
                ChasePlayer();
            }
            else if (!isSearching)
            {
                CheckForPlayer();
            }

            doorInteraction.CheckForDoors(); // Check for doors in Update
        }
        else
        {
            Debug.LogError("NavMeshAgent is not on a NavMesh in Update.");
        }
    }

    private IEnumerator SearchRoutine()
    {

        InitializeComponents();

        while (true)
        {
            if (!isChasing && agent.isOnNavMesh)
            {
                isSearching = true;
                currentWanderArea = wanderAreaManager.GetRandomWanderArea();
                agent.speed = patrolSpeed;
                animator.SetBool("isWalking", true);
                animator.SetBool("isLookingAround", false);

                if (agent.isOnNavMesh)
                {
                    agent.SetDestination(currentWanderArea.searchPoint.position);

                    while (agent.pathPending || (agent.isOnNavMesh && agent.remainingDistance > 0.5f))
                    {
                        CheckForPlayer();
                        if (isChasing) yield break;
                        yield return null;
                    }
                }
                else
                {
                    Debug.LogError("NavMeshAgent is not on a NavMesh while setting destination.");
                }

                float searchDuration = Random.Range(minSearchDuration, maxSearchDuration);
                yield return StartCoroutine(WanderAroundPoint(currentWanderArea, searchDuration));
                isSearching = false;
            }

            yield return null;
        }
    }

    private IEnumerator WanderAroundPoint(WanderArea wanderArea, float searchDuration)
    {
        float wanderEndTime = Time.time + searchDuration;
        Vector3 lastWanderPoint = Vector3.zero;

        while (Time.time < wanderEndTime && agent.isOnNavMesh)
        {
            Vector3 wanderTarget = GetRandomPointInWanderArea(wanderArea, lastWanderPoint);
            lastWanderPoint = wanderTarget;

            if (agent.isOnNavMesh)
            {
                agent.SetDestination(wanderTarget);
            }
            else
            {
                Debug.LogError("NavMeshAgent is not on a NavMesh while setting wander target.");
            }

            float wanderDuration = Random.Range(minWanderDuration, maxWanderDuration);
            float waitTimeBetweenPoints = Random.Range(minTimeBetweenWanderPoints, maxTimeBetweenWanderPoints);

            while (agent.isOnNavMesh && (agent.pathPending || (agent.isOnNavMesh && agent.remainingDistance > 0.5f)))
            {
                CheckForPlayer();
                if (isChasing) yield break;
                yield return null;
            }

            // Randomly stop and look around
            agent.isStopped = true;
            animator.SetBool("isWalking", false); // Stop walking animation
            animator.SetBool("isLookingAround", true); // Set looking around animation
            yield return new WaitForSeconds(wanderDuration);

            animator.SetBool("isLookingAround", false); // Stop looking around animation
            agent.isStopped = false;
            yield return new WaitForSeconds(waitTimeBetweenPoints);
        }
    }

    private Vector3 GetRandomPointInWanderArea(WanderArea wanderArea, Vector3 lastPoint)
    {
        Collider wanderCollider = wanderArea.wanderCollider;
        Vector3 randomPoint;

        // Ensure the random point is within the bounds of the wander area and not the same as the last point
        do
        {
            randomPoint = new Vector3(
                Random.Range(wanderCollider.bounds.min.x + edgeOffset, wanderCollider.bounds.max.x - edgeOffset),
                wanderCollider.bounds.center.y,
                Random.Range(wanderCollider.bounds.min.z + edgeOffset, wanderCollider.bounds.max.z - edgeOffset)
            );
        } while (!wanderCollider.bounds.Contains(randomPoint) || randomPoint == lastPoint);

        return randomPoint;
    }


    private bool IsPlayerInCone()
    {
        if (playerHide.IsHidden)
        {
            return false; // Player is hidden, do not detect through cone view
        }

        Vector3 directionToPlayer = (player.position - transform.position).normalized;
        float angleToPlayer = Vector3.Angle(transform.forward, directionToPlayer);

        if (angleToPlayer < coneAngle / 2 && Vector3.Distance(transform.position, player.position) <= coneRange)
        {
            return true;
        }
        return false;
    }

    private void CheckForPlayer()
    {
        if (agent.isOnNavMesh)
        {
            float distanceToPlayer = Vector3.Distance(player.position, transform.position);

            if (distanceToPlayer <= chaseRange)
            {
                isChasing = true;
                agent.speed = chaseSpeed;
                animator.SetBool("isRunning", true);
                animator.SetBool("isWalking", false);
                animator.SetBool("isLookingAround", false);
                Debug.Log("Player detected in chase range, starting chase.");
            }
            else if (IsPlayerInCone())
            {
                isChasing = true;
                agent.speed = chaseSpeed;
                animator.SetBool("isRunning", true);
                animator.SetBool("isWalking", false);
                animator.SetBool("isLookingAround", false);
                Debug.Log("Player detected in cone range, starting chase.");
            }
        }
        else
        {
            Debug.LogError("NavMeshAgent is not on a NavMesh while checking for player.");
        }
    }

    private void ChasePlayer()
    {
        if (playerHide.IsHidden)
        {
            float distanceToPlayer = Vector3.Distance(player.position, transform.position);
            if (distanceToPlayer > hideCheckRadius)
            {
                isChasing = false;
                animator.SetBool("isRunning", false);
                Debug.Log("Player is hidden and safe, resuming search routine.");

                // 60% chance to wander around the hiding spot
                if (Random.value < 0.6f)
                {
                    Transform closestWanderPoint = GetClosestWanderAreaPoint(player.position);
                    if (closestWanderPoint != null)
                    {
                        agent.SetDestination(closestWanderPoint.position);
                        animator.SetBool("isWalking", true);
                        animator.SetBool("isLookingAround", false);
                        agent.speed = patrolSpeed;
                        Debug.Log("Wandering around player's hiding spot.");
                        StartCoroutine(ResumeSearchAfterDelay(Random.Range(minWanderDuration, maxWanderDuration)));
                    }
                }
                else
                {
                    StartCoroutine(SearchRoutine());
                }
            }
            else
            {
                Debug.Log("Player is hiding but not safe, initiating jumpscare.");
                jumpscareHandler.TriggerJumpscare(transform.position);
            }
            return;
        }

        if (agent.isOnNavMesh)
        {
            NavMeshPath path = new NavMeshPath();
            if (agent.CalculatePath(player.position, path) && path.status == NavMeshPathStatus.PathComplete)
            {
                // Use NavMesh to chase the player
                agent.SetDestination(player.position);
                agent.speed = chaseSpeed;
                animator.SetBool("isRunning", true);
                animator.SetBool("isWalking", false);
                animator.SetBool("isLookingAround", false);

                float distanceToPlayer = Vector3.Distance(player.position, transform.position);
                if (distanceToPlayer > loseSightRange)
                {
                    isChasing = false;
                    animator.SetBool("isRunning", false);
                    Debug.Log("Lost sight of player, resuming search routine.");
                    StartCoroutine(SearchRoutine());
                }
            }
            else
            {
                // Direct movement towards the player if the NavMesh path is invalid
                DirectChasePlayer();
            }
        }
        else
        {
            Debug.LogError("NavMeshAgent is not on a NavMesh while chasing player.");
            DirectChasePlayer(); // Fallback to direct chase if not on NavMesh
        }
    }

    private IEnumerator ResumeSearchAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        StartCoroutine(SearchRoutine());
    }


    private void DirectChasePlayer()
    {
        // Set the speed and animation for chasing
        agent.speed = chaseSpeed;
        animator.SetBool("isRunning", true);
        animator.SetBool("isWalking", false);
        animator.SetBool("isLookingAround", false);

        // Calculate the direction to the player and move towards them
        Vector3 directionToPlayer = (player.position - transform.position).normalized;
        float step = chaseSpeed * Time.deltaTime; // Calculate the distance to move per frame

        // Rotate the slasher to face the player
        Quaternion lookRotation = Quaternion.LookRotation(directionToPlayer);
        transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * chaseSpeed);

        // Move the slasher towards the player
        transform.position = Vector3.MoveTowards(transform.position, player.position, step);

        // Continuously check for the nearest NavMesh point
        NavMeshHit hit;
        if (NavMesh.SamplePosition(transform.position, out hit, 1.0f, NavMesh.AllAreas))
        {
            // If a NavMesh point is found, re-enable the NavMeshAgent
            agent.Warp(hit.position);
            agent.isStopped = false;
        }
        else
        {
            Debug.LogWarning("No NavMesh point found near the AI.");
        }

        // Check the distance to the player
        float distanceToPlayer = Vector3.Distance(player.position, transform.position);
        if (distanceToPlayer <= chaseRange)
        {
            // Re-enable the NavMeshAgent when back on the NavMesh
            if (agent.isOnNavMesh)
            {
                agent.isStopped = false;
            }
        }
    }

    private Transform GetClosestWanderAreaPoint(Vector3 position)
    {
        float closestDistance = Mathf.Infinity;
        Transform closestPoint = null;

        foreach (WanderArea wanderArea in wanderAreaManager.wanderAreas)
        {
            float distance = Vector3.Distance(position, wanderArea.searchPoint.position);
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestPoint = wanderArea.searchPoint;
            }
        }

        return closestPoint;
    }


    private IEnumerator LookTowardsSound(Vector3 soundPosition)
    {
        // Calculate direction to the sound on the Y-axis only
        Vector3 directionToSound = (soundPosition - transform.position).normalized;
        directionToSound.y = 0; // Lock the Y-axis rotation
        Quaternion lookRotation = Quaternion.LookRotation(directionToSound);
        float lookDuration = 2f; // Duration to look towards the sound

        // Temporarily stop the agent from moving
        agent.isStopped = true;
        agent.updateRotation = false; // Prevent the agent from rotating automatically

        // Use DOTween to smoothly rotate towards the sound on the Y-axis
        transform.DORotateQuaternion(lookRotation, lookDuration).OnComplete(() =>
        {
            // Resume the agent's movement after the rotation is complete
            agent.isStopped = false;
            agent.updateRotation = true; // Allow the agent to control its rotation again

            Debug.Log("Finished looking towards sound.");
        });

        // Wait for the rotation to complete
        yield return new WaitForSeconds(lookDuration);
    }

    private IEnumerator InvestigateSound()
    {
        investigatingSound = true;
        agent.SetDestination(lastHeardSoundPosition);
        agent.speed = patrolSpeed;
        animator.SetBool("isWalking", true);
        animator.SetBool("isRunning", false);
        animator.SetBool("isLookingAround", false);

        while (agent.pathPending || agent.remainingDistance > 0.5f)
        {
            yield return null;
        }

        animator.SetBool("isWalking", false); // Stop walking animation
        animator.SetBool("isLookingAround", true); // Set looking around animation

        yield return StartCoroutine(LookTowardsSound(lastHeardSoundPosition));

        yield return new WaitForSeconds(Random.Range(minWanderDuration, maxWanderDuration)); // Look around for a random duration

        animator.SetBool("isLookingAround", false); // Stop looking around animation

        investigatingSound = false;
        soundCount = 0; // Reset sound count after investigating
        lastHeardAlertLevel = 0; // Reset the alert level after investigating
        soundsToInvestigate = Random.Range(minSoundsToInvestigate, maxSoundsToInvestigate); // Randomize for next investigation

        StartCoroutine(SearchRoutine()); // Resume the search routine
    }


    public void OnSoundHeard(Vector3 soundPosition, float radius, float alertLevel)
    {
        float distanceToSound = Vector3.Distance(transform.position, soundPosition);

        if (distanceToSound > radius)
        {
            // Sound is out of range, ignore it
            return;
        }

        if (Time.time < lastSoundResponseTime + Random.Range(soundResponseCooldownMin, soundResponseCooldownMax))
        {
            // Still in cooldown period, ignore the sound
            return;
        }

        if (alertLevel >= 2f) // High alert level, switch to chasing
        {
            isChasing = true;
            agent.speed = chaseSpeed;
            agent.SetDestination(soundPosition);
            animator.SetBool("isRunning", true);
            animator.SetBool("isWalking", false);
            animator.SetBool("isLookingAround", false);
            lastSoundResponseTime = Time.time; // Update the last response time
        }
        else if (alertLevel >= 1f) // Medium alert level, track sound events
        {
            if (distanceToSound <= investigationRange)
            {
                soundCount++;
                lastSoundTime = Time.time;
                lastHeardSoundPosition = soundPosition;
                lastHeardAlertLevel = alertLevel;

                if (soundCount >= soundsToInvestigate)
                {
                    StopCoroutine(SearchRoutine());
                    StartCoroutine(InvestigateSound());
                    lastSoundResponseTime = Time.time; // Update the last response time
                }
                else if (!isChasing) // Only look towards the sound if not chasing
                {
                    StartCoroutine(LookTowardsSound(soundPosition));
                    lastSoundResponseTime = Time.time; // Update the last response time
                }
            }
        }
        else if (!isChasing) // Low alert level, just look towards the sound if not chasing
        {
            StartCoroutine(LookTowardsSound(soundPosition));
            lastSoundResponseTime = Time.time; // Update the last response time
        }
    }

    public void ResetBehavior()
    {
        isChasing = false;
        isSearching = false;
        StopAllCoroutines(); // Stop any ongoing coroutines
        StartCoroutine(SearchRoutine()); // Restart the search routine
    }

    public void InitializeComponents()
    {
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (player == null) player = GameObject.FindGameObjectWithTag("Player").transform;
        if (animator == null) animator = GetComponent<Animator>();
        if (wanderAreaManager == null) wanderAreaManager = GameObject.FindObjectOfType<WanderAreaManager>();
        if (playerHide == null) playerHide = player.GetComponent<PlayerHide>();
        if (jumpscareHandler == null) jumpscareHandler = GetComponent<JumpscareHandler>();

        if (SoundEventSystem.Instance != null)
        {
            SoundEventSystem.Instance.OnSoundGenerated += OnSoundHeard;
        }
    }

    public void OpenDoor()
    {
        // Trigger the door-opening animation
        animator.SetTrigger("openDoor");
    }

    private void OnDrawGizmosSelected()
    {
        // Draw chase range
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, chaseRange);

        // Draw lose sight range
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, loseSightRange);

        // Draw cone range
        Gizmos.color = Color.yellow;
        Vector3 coneWorldPosition = transform.position + conePosition;
        Quaternion coneWorldRotation = Quaternion.Euler(coneRotation);

        Vector3 coneDirection = coneWorldRotation * Vector3.forward * coneRange;
        Quaternion leftRayRotation = Quaternion.AngleAxis(-coneAngle / 2, Vector3.up);
        Quaternion rightRayRotation = Quaternion.AngleAxis(coneAngle / 2, Vector3.up);
        Vector3 leftRayDirection = leftRayRotation * coneDirection;
        Vector3 rightRayDirection = rightRayRotation * coneDirection;

        Gizmos.DrawRay(coneWorldPosition, leftRayDirection);
        Gizmos.DrawRay(coneWorldPosition, rightRayDirection);
        Gizmos.DrawRay(coneWorldPosition, coneDirection);
        Gizmos.DrawLine(coneWorldPosition + leftRayDirection, coneWorldPosition + coneDirection);
        Gizmos.DrawLine(coneWorldPosition + rightRayDirection, coneWorldPosition + coneDirection);

        // Draw hide check radius
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, hideCheckRadius);
    }



}
