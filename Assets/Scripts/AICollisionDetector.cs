using UnityEngine;

public class AICollisionDetector : MonoBehaviour
{
    public float jumpscareRange = 1.5f; // Distance at which the jumpscare is triggered
    private Transform player;
    private bool jumpscareTriggered = false;
    public JumpscareHandler jumpscareHandler; // Reference to the JumpscareHandler
    private GameTimer gameTimer;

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
            TriggerJumpscare();
        }
    }

    void TriggerJumpscare()
    {
        gameTimer.StopTimer();
        jumpscareTriggered = true;
        jumpscareHandler.TriggerJumpscare(transform.position); // Pass the AI's current position
    }
}
