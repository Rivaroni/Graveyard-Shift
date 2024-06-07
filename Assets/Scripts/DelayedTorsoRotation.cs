using UnityEngine;

public class DelayedTorsoRotation : MonoBehaviour
{
    public Transform playerTransform;  // Reference to the player transform
    public float rotationSpeed = 5f;   // Speed at which the torso rotates
    public float maxRotationAngle = 10f; // Maximum angle the torso can rotate

    private Quaternion initialRotation;

    void Start()
    {
        initialRotation = transform.localRotation;
    }

    void Update()
    {
        // Get the mouse input for rotation
        float mouseX = Input.GetAxis("Mouse X");

        // Calculate the target rotation based on the player's rotation and mouse input
        float targetAngle = Mathf.Clamp(mouseX * maxRotationAngle, -maxRotationAngle, maxRotationAngle);
        Quaternion targetRotation = initialRotation * Quaternion.Euler(0, targetAngle, 0);

        // Smoothly interpolate the torso rotation towards the target rotation
        transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRotation, rotationSpeed * Time.deltaTime);
    }
}
