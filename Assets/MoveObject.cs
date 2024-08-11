using UnityEngine;

public class MoveObject : MonoBehaviour
{
    public float speed = 5f;  // Speed at which the road moves
    public Transform target;  // The target GameObject's transform to check against
    private Vector3 initialPosition;  // To store the initial position of the road

    void Start()
    {
        // Store the initial position of the road
        initialPosition = transform.position;
       // Debug.Log("Initial Position: " + initialPosition);
    }

    void Update()
    {
        // Move the road towards the left (along the X-axis)
        transform.Translate(-Vector3.left * speed * Time.deltaTime);

        // Check if the road has reached or passed the target's position
        if (transform.position.x >= target.position.x)
        {
            ResetRoadPosition();
        }
    }

    void ResetRoadPosition()
    {
        // Safeguard to ensure that the position is valid
        if (initialPosition != Vector3.zero)
        {
            // Reset the road back to its initial position
            transform.position = initialPosition;
//            Debug.Log("Road position reset to: " + initialPosition);
        }
        else
        {
          //  Debug.LogError("Initial position is not set correctly.");
        }
    }
}
