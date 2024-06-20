using UnityEngine;
using UnityEngine.AI;
using System.Collections;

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
                    Debug.Log("Setting destination to search point: " + currentWanderArea.searchPoint.position);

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
                Debug.Log("Starting to wander around point for " + searchDuration + " seconds.");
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
                Debug.Log("Wandering to new point: " + wanderTarget);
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
            Debug.Log("Looking around for " + wanderDuration + " seconds.");
            yield return new WaitForSeconds(wanderDuration);

            animator.SetBool("isLookingAround", false); // Stop looking around animation
            agent.isStopped = false;
            Debug.Log("Waiting for " + waitTimeBetweenPoints + " seconds before moving to next point.");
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
                Random.Range(wanderCollider.bounds.min.x, wanderCollider.bounds.max.x),
                wanderCollider.bounds.center.y,
                Random.Range(wanderCollider.bounds.min.z, wanderCollider.bounds.max.z)
            );
        } while (!wanderCollider.bounds.Contains(randomPoint) || randomPoint == lastPoint);

        return randomPoint;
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

    private bool IsPlayerInCone()
    {
        Vector3 directionToPlayer = (player.position - transform.position).normalized;
        float angleToPlayer = Vector3.Angle(transform.forward, directionToPlayer);

        if (angleToPlayer < coneAngle / 2 && Vector3.Distance(transform.position, player.position) <= coneRange)
        {
            return true;
        }
        return false;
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
                StartCoroutine(SearchRoutine());
            }
            else
            {
                Debug.Log("Player is hiding but not safe, initiating jumpscare.");
                jumpscareHandler.TriggerJumpscare();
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



    public void OpenDoor()
    {
        // Trigger the door-opening animation
        animator.SetTrigger("openDoor");
        Debug.Log("Triggering open door animation.");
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
