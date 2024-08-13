using UnityEngine;
using UnityEngine.AI;

public class ChaseBehavior : MonoBehaviour
{
    private NavMeshAgent agent;
    private Transform player;
    private Animator animator;
    private PlayerHide playerHide;
    private JumpscareHandler jumpscareHandler;
    public float chaseSpeed = 5.5f;
    public float loseSightRange = 15f;
    public float hideCheckRadius = 5f;
    public float accelerationTime = 2f; // Time to reach chase speed
    private float currentSpeed;
    private float accelerationRate;
    private HashSlingingSlasherAI aiController;

    // Added variables for stuck detection
    private Vector3 lastPosition;
    private float stuckTimer = 0f;
    public float stuckDuration = 1f; // Time to detect stuck AI
    // Variables for lose sight timer
    public float loseSightTime = 3f;
    private float loseSightTimer = 0f;
    public AudioSource audioSource;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        player = GameObject.FindGameObjectWithTag("Player").transform;
        playerHide = player.GetComponent<PlayerHide>();
        jumpscareHandler = GetComponent<JumpscareHandler>();
        aiController = GetComponent<HashSlingingSlasherAI>();

        currentSpeed = agent.speed;
        accelerationRate = chaseSpeed / accelerationTime;
    }

    void Update()
    {
        if (GameManager.gameover)
        {
            return; // Exit if the game is over
        }

        if (aiController.CurrentState == HashSlingingSlasherAI.AIState.Chasing)
        {
            AccelerateToChaseSpeed();

            // Stuck detection logic
            if (Vector3.Distance(transform.position, lastPosition) < 0.1f)
            {
                stuckTimer += Time.deltaTime;
                if (stuckTimer >= stuckDuration)
                {
                    agent.ResetPath(); // Reset the path instead of recalculating manually
                    stuckTimer = 0f;
                }
            }
            else
            {
                stuckTimer = 0f;
            }
            lastPosition = transform.position;

            // Check if the player is hiding
            if (playerHide.IsHidden)
            {
                float distanceToPlayer = Vector3.Distance(player.position, transform.position);

                if (distanceToPlayer <= hideCheckRadius)
                {
                    // Unhide the player by calling the Hide method with the original position
                    playerHide.Hide(playerHide.transform.position);
                }
                else
                {
                    StopChase();
                    aiController.ResumeSearch();
                }
                return;
            }

            if (agent.isOnNavMesh)
            {
                agent.SetDestination(player.position);

                float distanceToPlayer = Vector3.Distance(player.position, transform.position);

                if (distanceToPlayer > loseSightRange)
                {
                    loseSightTimer += Time.deltaTime;

                    if (loseSightTimer >= loseSightTime)
                    {
                        StopChase();
                        aiController.ResumeSearch();
                        loseSightTimer = 0f;
                    }
                }
                else
                {
                    loseSightTimer = 0f; // Reset the timer if the player comes back within sight
                }
            }
        }
    }

    private void AccelerateToChaseSpeed()
    {
        if (currentSpeed < chaseSpeed)
        {
            currentSpeed += accelerationRate * Time.deltaTime;
            agent.speed = currentSpeed;
        }
        else
        {
            agent.speed = chaseSpeed;
        }

        aiController.SetAnimatorState("isRunning", true);
        aiController.SetAnimatorState("isWalking", false);
        aiController.IsChasing = true;
    }

    public void StartChase()
    {
        currentSpeed = agent.speed;
        aiController.SetAnimatorState("isRunning", true);
        aiController.SetAnimatorState("isWalking", false);
        aiController.IsChasing = true;
    }

    public void StopChase()
    {
        aiController.SetAnimatorState("isRunning", false);
        aiController.SetAnimatorState("isWalking", false);
        aiController.IsChasing = false;
        agent.speed = 0f; // Stop the AI immediately
    }

    public void SetHighLoseSightRange()
    {
        loseSightRange = float.MaxValue;
    }

    public void ResetLoseSightRange()
    {
        loseSightRange = 15f; // Or any default value you want
    }
}
