using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using DG.Tweening;

public class HashSlingingSlasherAI : MonoBehaviour
{
    public float minSearchDuration = 2.0f;
    public float maxSearchDuration = 5.0f;
    public float chaseRange = 10f;
    public float loseSightRange = 15f;
    public float patrolSpeed = 3.5f;
    public float chaseSpeed = 5.5f;
    public float minWanderDuration = 1.0f;
    public float maxWanderDuration = 3.0f;
    public float minTimeBetweenWanderPoints = 0.5f;
    public float maxTimeBetweenWanderPoints = 1.5f;

    public float coneAngle = 45f;
    public float coneRange = 10f;
    public Vector3 conePosition;
    public Vector3 coneRotation;

    private NavMeshAgent agent;
    private Transform player;
    public bool isChasing = false;
    private bool isSearching = false;
    private WanderArea currentWanderArea;
    public DoorInteractionAI doorInteraction { get; private set; }
    private WanderAreaManager wanderAreaManager;
    private Animator animator;

    private PlayerHide playerHide;
    private JumpscareHandler jumpscareHandler;
    public float hideCheckRadius = 5f;

    public float edgeOffset = 5.0f;

    private SoundDetectionAI soundDetection;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        player = GameObject.FindGameObjectWithTag("Player").transform;
        doorInteraction = GetComponent<DoorInteractionAI>();
        wanderAreaManager = GameObject.FindObjectOfType<WanderAreaManager>();
        animator = GetComponent<Animator>();
        playerHide = player.GetComponent<PlayerHide>();
        jumpscareHandler = GetComponent<JumpscareHandler>();
        soundDetection = GetComponent<SoundDetectionAI>();

        if (agent.isOnNavMesh)
        {
            StartCoroutine(SearchRoutine());
        }
        else
        {
            Debug.LogError("NavMeshAgent is not on a NavMesh at Start.");
        }
    }

    void OnDestroy()
    {
        if (SoundEventSystem.Instance != null)
        {
            SoundEventSystem.Instance.OnSoundGenerated -= soundDetection.OnSoundHeard;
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

            doorInteraction.CheckForDoors();
        }
        else
        {
            Debug.LogError("NavMeshAgent is not on a NavMesh in Update.");
        }
    }

    public IEnumerator SearchRoutine()
    {
       // InitializeComponents();

        while (true)
        {
            if (!isChasing && !soundDetection.isInvestigating && agent.isOnNavMesh) // Check the flag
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
                        if (isChasing || soundDetection.isInvestigating) yield break; // Check the flag
                        yield return null;
                    }
                }
                else
                {
                    Debug.LogError("NavMeshAgent is not on a NavMesh while setting destination.");
                }

                float searchDuration = Random.Range(minSearchDuration, maxSearchDuration);
                yield return StartCoroutine(WanderAroundPoint(currentWanderArea.searchPoint.position, null, searchDuration)); // No radius
                isSearching = false;
            }

            yield return null;
        }
    }

    public IEnumerator WanderAroundPoint(Vector3 centerPoint, float? radius, float searchDuration)
    {
        float wanderEndTime = Time.time + searchDuration;
        Vector3 lastWanderPoint = Vector3.zero;

        while (Time.time < wanderEndTime && agent.isOnNavMesh)
        {
            if (soundDetection.isInvestigating) yield break; // Check if investigating

            Vector3 wanderTarget = radius.HasValue ? GetRandomPointAround(centerPoint, radius.Value, lastWanderPoint) : GetRandomPointInWanderArea(currentWanderArea, lastWanderPoint);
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
                if (isChasing || soundDetection.isInvestigating) yield break; // Check if investigating
                yield return null;
            }

            agent.isStopped = true;
            animator.SetBool("isWalking", false);
            animator.SetBool("isLookingAround", true);
            yield return new WaitForSeconds(wanderDuration);

            animator.SetBool("isLookingAround", false);
            agent.isStopped = false;
            yield return new WaitForSeconds(waitTimeBetweenPoints);
        }
    }

    private Vector3 GetRandomPointInWanderArea(WanderArea wanderArea, Vector3 lastPoint)
    {
        Collider wanderCollider = wanderArea.wanderCollider;
        Vector3 randomPoint;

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


    private Vector3 GetRandomPointAround(Vector3 origin, float radius, Vector3 lastPoint)
    {
        Vector3 randomPoint;

        do
        {
            randomPoint = new Vector3(
                Random.Range(origin.x - radius, origin.x + radius),
                origin.y,
                Random.Range(origin.z - radius, origin.z + radius)
            );
        } while (randomPoint == lastPoint);

        NavMeshHit hit;
        NavMesh.SamplePosition(randomPoint, out hit, radius, NavMesh.AllAreas);
        return hit.position;
    }



    private bool IsPlayerInCone()
    {
        if (playerHide.IsHidden)
        {
            return false;
        }

        Vector3 directionToPlayer = (player.position - transform.position).normalized;
        float angleToPlayer = Vector3.Angle(transform.forward, directionToPlayer);

        if (angleToPlayer < coneAngle / 2 && Vector3.Distance(transform.position, player.position) <= coneRange)
        {
            return true;
        }
        return false;
    }

    public void CheckForPlayer()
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
               // animator.SetBool("isLookingAround", false);
                Debug.Log("Player detected in chase range, starting chase.");
            }
            else if (IsPlayerInCone())
            {
                isChasing = true;
                agent.speed = chaseSpeed;
                animator.SetBool("isRunning", true);
                animator.SetBool("isWalking", false);
               // animator.SetBool("isLookingAround", false);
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

                if (Random.value < 0.6f)
                {
                    Transform closestWanderPoint = GetClosestWanderAreaPoint(player.position);
                    if (closestWanderPoint != null)
                    {
                        agent.SetDestination(closestWanderPoint.position);
                        animator.SetBool("isWalking", true);
                       // animator.SetBool("isLookingAround", false);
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
                agent.SetDestination(player.position);
                agent.speed = chaseSpeed;
                animator.SetBool("isRunning", true);
                animator.SetBool("isWalking", false);
                //animator.SetBool("isLookingAround", false);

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
                DirectChasePlayer();
            }
        }
        else
        {
            Debug.LogError("NavMeshAgent is not on a NavMesh while chasing player.");
            DirectChasePlayer();
        }
    }

    private IEnumerator ResumeSearchAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        StartCoroutine(SearchRoutine());
    }

    private void DirectChasePlayer()
    {
        agent.speed = chaseSpeed;
        animator.SetBool("isRunning", true);
        animator.SetBool("isWalking", false);
        //animator.SetBool("isLookingAround", false);

        Vector3 directionToPlayer = (player.position - transform.position).normalized;
        float step = chaseSpeed * Time.deltaTime;

        Quaternion lookRotation = Quaternion.LookRotation(directionToPlayer);
        transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * chaseSpeed);

        transform.position = Vector3.MoveTowards(transform.position, player.position, step);

        NavMeshHit hit;
        if (NavMesh.SamplePosition(transform.position, out hit, 1.0f, NavMesh.AllAreas))
        {
            agent.Warp(hit.position);
            agent.isStopped = false;
        }
        else
        {
            Debug.LogWarning("No NavMesh point found near the AI.");
        }

        float distanceToPlayer = Vector3.Distance(player.position, transform.position);
        if (distanceToPlayer <= chaseRange)
        {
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

    public void InitializeComponents()
    {
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (player == null) player = GameObject.FindGameObjectWithTag("Player").transform;
        if (animator == null) animator = GetComponent<Animator>();
        if (wanderAreaManager == null) wanderAreaManager = GameObject.FindObjectOfType<WanderAreaManager>();
        if (playerHide == null) playerHide = player.GetComponent<PlayerHide>();
        if (jumpscareHandler == null) jumpscareHandler = GetComponent<JumpscareHandler>();
        if (soundDetection == null) soundDetection = GetComponent<SoundDetectionAI>(); // Ensure soundDetection is initialized

        if (SoundEventSystem.Instance != null && soundDetection != null)
        {
            SoundEventSystem.Instance.OnSoundGenerated += soundDetection.OnSoundHeard;
        }
    }

    public void ResetBehavior()
    {
        isChasing = false;
        isSearching = false;
        StopAllCoroutines(); // Stop any ongoing coroutines

        NavMeshHit hit;
        if (NavMesh.SamplePosition(transform.position, out hit, 1.0f, NavMesh.AllAreas))
        {
            agent.Warp(hit.position);
            Debug.Log("Warped AI to closest NavMesh point.");
        }
        else
        {
            Debug.LogError("No NavMesh point found near the AI to warp.");
        }

        StartCoroutine(SearchRoutine());
    }



}
