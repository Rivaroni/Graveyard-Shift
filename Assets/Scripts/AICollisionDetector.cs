using UnityEngine;

public class AICollisionDetector : MonoBehaviour
{
    public float jumpscareRange = 1.5f; // Distance at which the jumpscare is triggered
    private Transform player;
    private bool jumpscareTriggered = false;
    public JumpscareHandler jumpscareHandler; // Reference to the JumpscareHandler
    private GameTimer gameTimer;
    public LayerMask obstacleLayer; // LayerMask to specify which layers count as obstacles

    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform;
        gameTimer = FindObjectOfType<GameTimer>();
        if (gameTimer == null)
        {
            Debug.LogError("GameTimer not found in the scene.");
        }
    }

    void Update()
    {
        if (!jumpscareTriggered && Vector3.Distance(transform.position, player.position) <= jumpscareRange)
        {
            if (IsClearLineOfSight())
            {
                TriggerJumpscare();
            }
        }
    }

    bool IsClearLineOfSight()
    {
        Vector3 directionToPlayer = (player.position - transform.position).normalized;
        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        // Perform a raycast to check for obstacles
        if (Physics.Raycast(transform.position, directionToPlayer, distanceToPlayer, obstacleLayer))
        {
            return false; // There is an obstacle in the way
        }

        return true; // No obstacle in the way
    }

    void TriggerJumpscare()
    {
        gameTimer.StopTimer();
        //jumpscareTriggered = true;
       // jumpscareHandler.TriggerJumpscare(transform.position); // Pass the AI's current position
    }
}
