using UnityEngine;

public class MoveObject : MonoBehaviour
{
    public float speed;  // Speed at which the object moves
    public Transform target;  // The target point that the object moves toward
    private Vector3 initialPosition;  // To store the initial position of the object

    public void Initialize(float moveSpeed, Transform moveTarget)
    {
        speed = moveSpeed;
        target = moveTarget;
        initialPosition = transform.position;
    }

    private void Start()
    {
        initialPosition = transform.position;
    }

    void Update()
    {
        if (target == null)
        {
            Debug.LogError("Target is not set for " + gameObject.name);
            return;
        }

        // Move the object toward the target
        transform.Translate(-Vector3.left * speed * Time.deltaTime);

        // Check if the object has reached or passed the target's position
        if (transform.position.x >= target.position.x)
        {
            ResetPosition();
        }
    }

    void ResetPosition()
    {
        // Reset the object back to its initial position
        transform.position = initialPosition;
    }
}
