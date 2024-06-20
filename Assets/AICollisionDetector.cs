using UnityEngine;

public class AICollisionDetector : MonoBehaviour
{
    public float jumpscareRange = 1.5f; // Distance at which the jumpscare is triggered
    private Transform player;
    private bool jumpscareTriggered = false;
    public JumpscareHandler jumpscareHandler; // Reference to the JumpscareHandler

    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform;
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
        jumpscareTriggered = true;
        jumpscareHandler.TriggerJumpscare(transform.position); // Pass the AI's current position
    }
}
