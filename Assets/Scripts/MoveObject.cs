using UnityEngine;

public class MoveObject : MonoBehaviour
{
    public float speed;  // Speed at which the object moves
    public Transform target;  // The target point that the object moves toward
    private Vector3 initialPosition;  // To store the initial position of the object
    public bool destroyOnReach = false;  // Boolean to determine if the object should be destroyed on reaching the target
    public GameObject objectToRotate;  // The GameObject to rotate on spawn

    public void Initialize(float moveSpeed, Transform moveTarget, bool shouldDestroyOnReach)
    {
        speed = moveSpeed;
        target = moveTarget;
        destroyOnReach = shouldDestroyOnReach;
        initialPosition = transform.position;

        // Apply random Y-axis rotation to the objectToRotate if it is set
        if (objectToRotate != null)
        {
            float randomYRotation = Random.Range(0f, 360f);
            objectToRotate.transform.rotation = Quaternion.Euler(-90, 0f, randomYRotation);
        }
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
            if (destroyOnReach)
            {
                Destroy(gameObject);
            }
            else
            {
                ResetPosition();
            }
        }
    }

    void ResetPosition()
    {
        // Reset the object back to its initial position
        transform.position = initialPosition;
    }
}
