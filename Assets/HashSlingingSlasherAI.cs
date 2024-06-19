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

    private NavMeshAgent agent;
    private Transform player;
    private bool isChasing = false;
    private bool isSearching = false;
    private WanderArea currentWanderArea;
    private DoorInteractionAI doorInteraction; // Reference to the DoorInteraction component
    private WanderAreaManager wanderAreaManager; // Reference to the WanderAreaManager
    private Animator animator; // Reference to the Animator component

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        player = GameObject.FindGameObjectWithTag("Player").transform;
        doorInteraction = GetComponent<DoorInteractionAI>(); // Get the DoorInteraction component
        wanderAreaManager = GameObject.FindObjectOfType<WanderAreaManager>(); // Get the WanderAreaManager in the scene
        animator = GetComponent<Animator>(); // Get the Animator component

        if (agent.isOnNavMesh)
        {
            StartCoroutine(SearchRoutine());
        }
        else
        {
            Debug.LogError("NavMeshAgent is not on a NavMesh.");
        }
    }

    void Update()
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

        // Update animation based on the agent's speed and status
        if (isChasing)
        {
            animator.SetBool("isRunning", true);
            animator.SetBool("isWalking", false);
            animator.SetBool("isLookingAround", false);
        }
        else if (isSearching || agent.velocity.magnitude > 0.1f)
        {
            animator.SetBool("isRunning", false);
            animator.SetBool("isWalking", true);
            animator.SetBool("isLookingAround", false);
        }
        else
        {
            animator.SetBool("isRunning", false);
            animator.SetBool("isWalking", false);
            animator.SetBool("isLookingAround", true);
        }
    }

    private IEnumerator SearchRoutine()
    {
        while (true)
        {
            if (!isChasing)
            {
                isSearching = true;
                currentWanderArea = wanderAreaManager.GetRandomWanderArea();
                agent.speed = patrolSpeed;

                if (agent.isOnNavMesh)
                {
                    agent.SetDestination(currentWanderArea.searchPoint.position);

                    while (agent.pathPending || agent.remainingDistance > 0.5f)
                    {
                        CheckForPlayer();
                        if (isChasing) yield break;
                        yield return null;
                    }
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

        while (Time.time < wanderEndTime)
        {
            Vector3 wanderTarget = GetRandomPointInWanderArea(wanderArea, lastWanderPoint);
            lastWanderPoint = wanderTarget;

            if (agent.isOnNavMesh)
            {
                agent.SetDestination(wanderTarget);
            }

            float wanderDuration = Random.Range(minWanderDuration, maxWanderDuration);
            float waitTimeBetweenPoints = Random.Range(minTimeBetweenWanderPoints, maxTimeBetweenWanderPoints);

            while (agent.isOnNavMesh && (agent.pathPending || agent.remainingDistance > 0.5f))
            {
                CheckForPlayer();
                if (isChasing) yield break;
                yield return null;
            }

            yield return new WaitForSeconds(wanderDuration);

            // Randomly stop and look around
            agent.isStopped = true;
            animator.SetBool("isLookingAround", true);
            yield return new WaitForSeconds(waitTimeBetweenPoints);
            animator.SetBool("isLookingAround", false);
            agent.isStopped = false;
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
            }
        }
    }

    private void ChasePlayer()
    {
        if (agent.isOnNavMesh)
        {
            agent.SetDestination(player.position);
            float distanceToPlayer = Vector3.Distance(player.position, transform.position);
            if (distanceToPlayer > loseSightRange)
            {
                isChasing = false;
                StartCoroutine(SearchRoutine());
            }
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
    }
}
