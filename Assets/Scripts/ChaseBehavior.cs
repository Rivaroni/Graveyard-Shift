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
    private bool isChasing;  // Added variable to track whether chasing has started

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

        // Find the CaughtAudioSource on the child of the player
        Transform caughtAudioTransform = player.Find("CaughtAudioSource");

        // Check if the object was found
        if (caughtAudioTransform != null)
        {
            // Get the AudioSource component from the found object
            audioSource = caughtAudioTransform.GetComponent<AudioSource>();

            if (audioSource != null)
            {
//                Debug.Log("CaughtAudioSource found and AudioSource component retrieved.");
            }
            else
            {
                Debug.LogWarning("CaughtAudioSource found, but no AudioSource component attached.");
            }
        }
        else
        {
            Debug.LogWarning("CaughtAudioSource object not found in the player's hierarchy.");
        }

        currentSpeed = agent.speed;
        accelerationRate = chaseSpeed / accelerationTime;
        isChasing = false;  // Initialize as not chasing
    }

    void Update()
    {
        if (GameManager.gameover)
        {
            return; // Exit if the game is over
        }

        if (aiController.CurrentState == HashSlingingSlasherAI.AIState.Chasing)
        {
            if (!isChasing)
            {
                StartChase();  // Only call StartChase once when the chase begins
            }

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

//        Debug.Log($"Chase Speed: {chaseSpeed}, Current Speed: {currentSpeed}, Agent Speed: {agent.speed}");

        aiController.SetAnimatorState("isRunning", true);
        aiController.SetAnimatorState("isWalking", false);
        aiController.IsChasing = true;
    }

    public void StartChase()
    {
        if (isChasing) return;  // Prevent setting the speed again if already chasing

        // Set the current speed to a value lower than the chase speed, such as the patrol speed
        currentSpeed = aiController.patrolSpeed;  // This assumes the agent's speed is lower at the start, like patrol speed.
        //agent.speed = currentSpeed;  // Set the agent's speed to the starting speed.

      //  Debug.Log($"Starting Chase. Initial Speed: {currentSpeed}");

        aiController.SetAnimatorState("isRunning", true);
        aiController.SetAnimatorState("isWalking", false);
        aiController.IsChasing = true;

        isChasing = true;  // Mark that the chase has started
    }

    public void StopChase()
    {
        aiController.SetAnimatorState("isRunning", false);
        aiController.SetAnimatorState("isWalking", false);
        aiController.IsChasing = false;
        agent.speed = 0f; // Stop the AI immediately

        //Debug.Log("Chase Stopped. Agent Speed set to 0.");

        isChasing = false;  // Reset the chase state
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
