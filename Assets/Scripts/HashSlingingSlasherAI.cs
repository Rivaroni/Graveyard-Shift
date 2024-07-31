using UnityEngine;
using System.Collections;
using UnityEngine.AI;
using DG.Tweening;

public class HashSlingingSlasherAI : MonoBehaviour
{
    public enum AIState { Idle, Searching, Chasing, Investigating, Event }

    public AIState CurrentState { get; private set; }

    public float minSearchDuration = 2.0f;
    public float maxSearchDuration = 5.0f;
    public float chaseRange = 10f;
    public float patrolSpeed = 3.5f;
    public float coneAngle = 45f;
    public float coneRange = 10f;
    public Vector3 conePosition;
    public Vector3 coneRotation;

    public NavMeshAgent agent;
    public Transform player;
    private WanderArea currentWanderArea;
    public DoorInteractionAI doorInteraction { get; private set; }
    private WanderAreaManager wanderAreaManager;
    public Animator animator;

    private PlayerHide playerHide;
    private JumpscareHandler jumpscareHandler;

    private SoundDetectionAI soundDetection;
    private WanderBehavior wanderBehavior;
    private ChaseBehavior chaseBehavior;
    private Coroutine currentRoutine;
    private bool hasPlayedChaseAudio = false;
    private bool hasPlayedGotAwayAudio = false;
    private bool isGotAwayAudioPlaying = false;

    private float offset = 10f;

    public bool IsChasing
    {
        get { return CurrentState == AIState.Chasing; }
        set
        {
            if (value && CurrentState != AIState.Chasing)
            {
                TransitionToState(AIState.Chasing);
            }
        }
    }

    void Start()
    {
        InitializeComponents();

        if (agent.isOnNavMesh)
        {
            TransitionToState(AIState.Idle);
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
            switch (CurrentState)
            {
                case AIState.Searching:
                    CheckForPlayer();
                    break;
                case AIState.Chasing:
                    chaseBehavior.StartChase();
                    break;
                case AIState.Investigating:
                    // Investigation behavior is handled in the SoundDetectionAI
                    break;
                case AIState.Event:
                    // Event behavior handled in ScaryEventManager
                    break;
            }

            // Ensure the AI stops looking around when moving
            if (agent.velocity == Vector3.zero)
            {
                SetAnimatorState("isWalking", false);
                //SetAnimatorState("isLookingAround", false);
            }
            else
            {
                //SetAnimatorState("isWalking", true);
            }
        }
        else
        {
            Debug.LogError("NavMeshAgent is not on a NavMesh in Update.");
        }
    }


    public void TransitionToState(AIState newState)
    {
        if (CurrentState == newState)
            return;

        ExitState(CurrentState);
        EnterState(newState);

        CurrentState = newState;
        Debug.Log($"NEW STATE: {newState}");

        agent.Warp(FindValidNavMeshPosition(transform.position, offset));
    }


    private void EnterState(AIState newState)
    {
        StopAllCoroutines();

        switch (newState)
        {
            case AIState.Idle:
                StartSearch();
                break;
            case AIState.Searching:
                StartSearch();
                break;
            case AIState.Chasing:
                agent.speed = chaseBehavior.chaseSpeed;
                SetAnimatorState("isRunning", true);
                SetAnimatorState("isWalking", false);
                if (!hasPlayedChaseAudio && !isGotAwayAudioPlaying)
                {
                    AudioManager.Instance.PlaySFX("sfx_caught", 0.3f);
                    hasPlayedChaseAudio = true;
                    hasPlayedGotAwayAudio = false;
                }
                break;
            case AIState.Investigating:
                SetAnimatorState("isWalking", true);
                SetAnimatorState("isRunning", false);
                break;
            case AIState.Event:
                SetAnimatorState("isWalking", true);
                SetAnimatorState("isRunning", false);
                break;
        }
    }

    private void ExitState(AIState oldState)
    {
        switch (oldState)
        {
            case AIState.Chasing:
                chaseBehavior.StopChase();
                SetAnimatorState("isRunning", false);
                if (!hasPlayedGotAwayAudio)
                {
                    AudioManager.Instance.PlaySFX("sfx_gotaway", 0.3f);
                    isGotAwayAudioPlaying = true;
                    StartCoroutine(ResetGotAwayAudioFlag());
                    hasPlayedGotAwayAudio = true;
                    hasPlayedChaseAudio = false;
                }
                break;
            case AIState.Searching:
            case AIState.Event:
                break;
        }

        Debug.Log($"EXIT STATE: {oldState}");
    }

    private IEnumerator ResetGotAwayAudioFlag()
    {
        yield return new WaitForSeconds(AudioManager.Instance.GetClipLength("sfx_gotaway"));
        isGotAwayAudioPlaying = false;
    }

    public void SetAnimatorState(string parameter, bool state)
    {
        animator.SetBool(parameter, state);
    }

    private void StartSearch()
    {
//        Debug.Log("Starting search...");
        SetAnimatorState("isWalking", false); // Ensure walking animation is set to false
        currentRoutine = StartCoroutine(SearchRoutine());
    }

    private IEnumerator SearchRoutine()
    {
        Debug.Log("Entering SearchRoutine...");
        if (!agent.isOnNavMesh)
        {
            agent.Warp(FindValidNavMeshPosition(transform.position, offset));
        }
        Debug.Log("SearchRoutine: Warped agent to valid NavMesh position.");

        while (true)
        {
            if (!IsChasing && CurrentState == AIState.Searching && agent.isOnNavMesh)
            {
                currentWanderArea = wanderAreaManager.GetRandomWanderArea();
                agent.speed = patrolSpeed;
                SetAnimatorState("isWalking", true);
                SetAnimatorState("isLookingAround", false);
                Debug.Log("Started searching. Moving to a new wander area.");

                if (agent.isOnNavMesh)
                {
                    agent.SetDestination(currentWanderArea.searchPoint.position);

                    while (agent.pathPending || (agent.isOnNavMesh && agent.remainingDistance > 0.5f))
                    {
                        CheckForPlayer();
                        if (IsChasing || CurrentState != AIState.Searching)
                        {
                            yield break;
                        }
                        yield return null;
                    }
                }
                else
                {
                    Debug.LogError("NavMeshAgent is not on a NavMesh while setting destination.");
                }

                float searchDuration = Random.Range(minSearchDuration, maxSearchDuration);
                wanderBehavior.SetCurrentWanderArea(currentWanderArea);
                Debug.Log($"Wandering around point for {searchDuration} seconds.");
                yield return StartCoroutine(wanderBehavior.WanderAroundPoint(currentWanderArea.searchPoint.position, searchDuration));

                if (!IsChasing && CurrentState == AIState.Searching)
                {
                    TransitionToState(AIState.Idle);
                }
            }

            // Ensure AI is set to idle if not moving
            if (agent.velocity == Vector3.zero)
            {
                SetAnimatorState("isWalking", false);
                SetAnimatorState("isLookingAround", false);
            }

            yield return null;
        }
    }

    public bool IsPlayerInCone()
    {
        if (playerHide.IsHidden)
        {
            return false;
        }

        Vector3 directionToPlayer = (player.position - transform.position).normalized;
        float angleToPlayer = Vector3.Angle(transform.forward, directionToPlayer);

        if (angleToPlayer < coneAngle / 2)
        {
            float distanceToPlayer = Vector3.Distance(transform.position, player.position);
            if (distanceToPlayer <= coneRange)
            {
                // Cast a ray to check if there is an obstacle between the AI and the player
                if (!Physics.Raycast(transform.position, directionToPlayer, distanceToPlayer, LayerMask.GetMask("Obstacle")))
                {
                    return true;
                }
            }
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
                Debug.Log("Player detected in chase range, starting chase.");
            }
            else if (IsPlayerInCone())
            {
                IsChasing = true;
                Debug.Log("Player detected in cone range, starting chase.");
            }
        }
        else
        {
            Debug.LogError("NavMeshAgent is not on a NavMesh while checking for player.");
        }
    }

    public void ResumeSearch()
    {
        Debug.Log("Resuming search after delay.");
        StartCoroutine(ResumeSearchAfterDelay(Random.Range(wanderBehavior.minWanderDuration, wanderBehavior.maxWanderDuration)));
    }

    private IEnumerator ResumeSearchAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        TransitionToState(AIState.Searching);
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
        if (doorInteraction == null) doorInteraction = GetComponent<DoorInteractionAI>();
        if (wanderBehavior == null) wanderBehavior = GetComponent<WanderBehavior>();

        if (SoundEventSystem.Instance != null && soundDetection != null)
        {
            SoundEventSystem.Instance.OnSoundGenerated += soundDetection.OnSoundHeard;
        }
    }

    public void ResetBehavior()
    {
        TransitionToState(AIState.Idle);
        hasPlayedChaseAudio = false;
        StopAllCoroutines();
        Debug.Log("Resetting behavior.");

        agent.Warp(FindValidNavMeshPosition(transform.position, offset));
        Debug.Log("ResetBehavior: Warped agent to valid NavMesh position.");

        TransitionToState(AIState.Searching);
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

    private Vector3 FindValidNavMeshPosition(Vector3 position, float offset)
    {
        NavMeshHit hit;
        if (NavMesh.SamplePosition(position, out hit, 1.0f, NavMesh.AllAreas))
        {
            RaycastHit wallHit;
            if (Physics.Raycast(hit.position, -hit.normal, out wallHit, offset, LayerMask.GetMask("Wall")))
            {
                return hit.position + hit.normal * offset;
            }
            else
            {
                return hit.position;
            }
        }
        return position;
    }

}
