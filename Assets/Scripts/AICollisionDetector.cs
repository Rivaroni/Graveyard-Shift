using System.Collections;
using UnityEngine;

public class AICollisionDetector : MonoBehaviour
{
    public float jumpscareRange = 1.5f; // Distance at which the jumpscare is triggered
    private Transform player;
    private bool jumpscareTriggered = false;
    public JumpscareHandler jumpscareHandler; // Reference to the JumpscareHandler
    private GameTimer gameTimer;
    public LayerMask obstacleLayer; // LayerMask to specify which layers count as obstacles
    public float unhideDelay = 0.05f; // Delay after un-hiding the player before triggering the jumpscare

    private PlayerHide playerHide;
    private bool isUnhiding = false; // Track if the unhide process is ongoing

    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform;
        playerHide = player.GetComponent<PlayerHide>();

        gameTimer = FindObjectOfType<GameTimer>();
        if (gameTimer == null)
        {
            Debug.LogError("GameTimer not found in the scene.");
        }
    }

    void Update()
    {
        // Skip update if jumpscare has been triggered or the player is hidden
        if (jumpscareTriggered || playerHide == null || playerHide.IsHidden)
            return;

        if (Vector3.Distance(transform.position, player.position) <= jumpscareRange)
        {
            if (IsClearLineOfSight())
            {
                TriggerJumpscare(); // Trigger jumpscare if the player is within range and visible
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
        jumpscareTriggered = true;
        jumpscareHandler.TriggerJumpscare(transform.position); // Pass the AI's current position
    }
}
