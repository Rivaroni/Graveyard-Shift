using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using DG.Tweening;

public class HashSlingingSlasherAI : MonoBehaviour
{
    public float minSearchDuration = 2.0f;
    public float maxSearchDuration = 5.0f;
    public float chaseRange = 10f;
    public float patrolSpeed = 3.5f;
    public float coneAngle = 45f;
    public float coneRange = 10f;
    public Vector3 conePosition;
    public Vector3 coneRotation;

    public NavMeshAgent agent;
    private Transform player;
    private bool isChasing = false;
    private bool isSearching = false;
    private WanderArea currentWanderArea;
    public DoorInteractionAI doorInteraction { get; private set; }
    private WanderAreaManager wanderAreaManager;
    public Animator animator;

    private PlayerHide playerHide;
    private JumpscareHandler jumpscareHandler;

    private SoundDetectionAI soundDetection;
    private WanderBehavior wanderBehavior;
    private ChaseBehavior chaseBehavior;
    private bool hasPlayedChaseAudio = false;
    private bool hasPlayedGotAwayAudio = false;

    public bool IsChasing
    {
        get { return isChasing; }
        set
        {
            if (isChasing != value)
            {
                isChasing = value;
                if (isChasing && !hasPlayedChaseAudio)
                {
                    AudioManager.Instance.PlaySFX("sfx_caught", 0.05f);
                    hasPlayedChaseAudio = true;
                    hasPlayedGotAwayAudio = false; // Reset got away audio flag
                }
                else if (!isChasing && !hasPlayedGotAwayAudio)
                {
                    AudioManager.Instance.PlaySFX("sfx_gotaway", 0.05f);
                    hasPlayedGotAwayAudio = true;
                }
            }
        }
    }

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
        wanderBehavior = GetComponent<WanderBehavior>();
        chaseBehavior = GetComponent<ChaseBehavior>();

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
            if (IsChasing)
            {
                animator.SetBool("isWalking", false);
                chaseBehavior.StartChase();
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
        while (true)
        {
            if (!IsChasing && !soundDetection.isInvestigating && agent.isOnNavMesh) // Check the flag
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
                        if (IsChasing || soundDetection.isInvestigating) yield break; // Check the flag
                        yield return null;
                    }
                }
                else
                {
                    Debug.LogError("NavMeshAgent is not on a NavMesh while setting destination.");
                }

                float searchDuration = Random.Range(minSearchDuration, maxSearchDuration);
                wanderBehavior.SetCurrentWanderArea(currentWanderArea);
                yield return StartCoroutine(wanderBehavior.WanderAroundPoint(currentWanderArea.searchPoint.position, null, searchDuration, () => isSearching = false));
            }

            yield return null;
        }
    }

    public bool IsPlayerInCone()
    {
        if (playerHide.IsHidden)
        {
            // Debug.Log("Player is hidden, not in cone.");
            return false;
        }

        Vector3 directionToPlayer = (player.position - transform.position).normalized;
        float angleToPlayer = Vector3.Angle(transform.forward, directionToPlayer);

        // Debug.Log($"Angle to player: {angleToPlayer}, Cone angle: {coneAngle / 2}");

        if (angleToPlayer < coneAngle / 2)
        {
            float distanceToPlayer = Vector3.Distance(transform.position, player.position);
            // Debug.Log($"Distance to player: {distanceToPlayer}, Cone range: {coneRange}");

            if (distanceToPlayer <= coneRange)
            {
                // Debug.Log("Player is within cone range and angle.");
                return true;
            }
            else
            {
                // Debug.Log("Player is within cone angle but out of range.");
            }
        }
        else
        {
            // Debug.Log("Player is outside of cone angle.");
        }

        return false;
    }

    public bool IsPlayerInChaseRange()
    {
        return Vector3.Distance(player.position, transform.position) <= chaseRange;
    }

    public void CheckForPlayer()
    {
        if (agent.isOnNavMesh)
        {
            float distanceToPlayer = Vector3.Distance(player.position, transform.position);

            if (distanceToPlayer <= chaseRange)
            {
                IsChasing = true;
                agent.speed = chaseBehavior.chaseSpeed;
                animator.SetBool("isRunning", true);
                animator.SetBool("isWalking", false);
                // Debug.Log("Player detected in chase range, starting chase.");
            }
            else if (IsPlayerInCone())
            {
                IsChasing = true;
                agent.speed = chaseBehavior.chaseSpeed;
                animator.SetBool("isRunning", true);
                animator.SetBool("isWalking", false);
                // Debug.Log("Player detected in cone range, starting chase.");
            }
        }
        else
        {
            Debug.LogError("NavMeshAgent is not on a NavMesh while checking for player.");
        }
    }

    public void ResumeSearch()
    {
        StartCoroutine(ResumeSearchAfterDelay(Random.Range(wanderBehavior.minWanderDuration, wanderBehavior.maxWanderDuration)));
    }

    private IEnumerator ResumeSearchAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        StartCoroutine(SearchRoutine());
    }

    public void InitializeComponents()
    {
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (player == null) player = GameObject.FindGameObjectWithTag("Player").transform;
        if (animator == null) animator = GetComponent<Animator>();
        if (wanderAreaManager == null) wanderAreaManager = GameObject.FindObjectOfType<WanderAreaManager>();
        if (playerHide == null) playerHide = player.GetComponent<PlayerHide>();
        if (jumpscareHandler == null) jumpscareHandler = GetComponent<JumpscareHandler>();
        if (soundDetection == null) soundDetection = GetComponent<SoundDetectionAI>();
        if (chaseBehavior == null) chaseBehavior = GetComponent<ChaseBehavior>();

        if (SoundEventSystem.Instance != null && soundDetection != null)
        {
            SoundEventSystem.Instance.OnSoundGenerated += soundDetection.OnSoundHeard;
        }
    }

    public void ResetBehavior()
    {
        IsChasing = false; // Use the property to reset the flag and play got away audio
        isSearching = false;
        chaseBehavior.StopChase();
        hasPlayedChaseAudio = false;
        StopAllCoroutines();

        NavMeshHit hit;
        if (NavMesh.SamplePosition(transform.position, out hit, 1.0f, NavMesh.AllAreas))
        {
            agent.Warp(hit.position);
            // Debug.Log("ResetBehavior: Warped agent to valid NavMesh position.");
        }
        else
        {
            Debug.LogError("No NavMesh point found near the AI to warp.");
        }

        StartCoroutine(SearchRoutine());
    }

    void OnDrawGizmos()
    {
        if (player == null)
        {
            player = GameObject.FindGameObjectWithTag("Player")?.transform;
        }

        Vector3 coneOrigin = transform.position + transform.TransformDirection(conePosition);
        Vector3 forward = Quaternion.Euler(coneRotation) * transform.forward;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(coneOrigin, 0.5f);
        Gizmos.DrawRay(coneOrigin, forward * coneRange);

        Vector3 rightBoundary = Quaternion.Euler(0, coneAngle / 2, 0) * forward;
        Vector3 leftBoundary = Quaternion.Euler(0, -coneAngle / 2, 0) * forward;

        Gizmos.color = Color.red;
        Gizmos.DrawRay(coneOrigin, rightBoundary * coneRange);
        Gizmos.DrawRay(coneOrigin, leftBoundary * coneRange);

        Vector3 endPointRight = coneOrigin + rightBoundary * coneRange;
        Vector3 endPointLeft = coneOrigin + leftBoundary * coneRange;
        Gizmos.DrawLine(endPointRight, endPointLeft);
    }
}
