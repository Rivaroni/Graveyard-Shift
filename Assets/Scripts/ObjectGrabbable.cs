using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ObjectGrabbable : MonoBehaviour
{
    private Rigidbody objectRigidbody;
    private Transform objectGrabPointTransform;
    private Collider playerCollider; // Reference to the player's collider
    private EvolveGames.PlayerController playerController; // Reference to the PlayerController script
    private Vector3 previousObjectPosition;
    private Vector3 previousMousePosition;
    private Vector3 currentVelocity;
    private GameObject player; // Reference to the player object

    [SerializeField] private float forwardForceMultiplier = 10f; // Multiplier for the forward force
    [SerializeField] private float rotationalForceMultiplier = 10f; // Multiplier for the rotational force
    [SerializeField] private float movementThreshold = 0.1f; // Threshold to consider as movement
    [SerializeField] private float playerSpeedThreshold = 3.0f; // Speed threshold for applying forward force
    [SerializeField] private float maxForwardForce = 20f; // Maximum forward force applied to the object

    private void Awake()
    {
        objectRigidbody = GetComponent<Rigidbody>();
        player = GameObject.FindWithTag("Player");
        playerCollider = player.GetComponent<Collider>(); // Find player collider by tag
        playerController = player.GetComponent<EvolveGames.PlayerController>(); // Get the PlayerController component
    }

    public void Grab(Transform objectGrabPointTransform)
    {
        this.objectGrabPointTransform = objectGrabPointTransform;

        objectRigidbody.useGravity = false;
        Physics.IgnoreCollision(GetComponent<Collider>(), playerCollider, true);

        // Initialize the previous positions
        previousObjectPosition = transform.position;
        previousMousePosition = Input.mousePosition;
    }

    public void Drop()
    {
        this.objectGrabPointTransform = null;
        objectRigidbody.useGravity = true;
        Physics.IgnoreCollision(GetComponent<Collider>(), playerCollider, false);

        // Set the object's velocity to the calculated velocity
        objectRigidbody.velocity = currentVelocity;

        // Calculate player speed and apply dynamic forward force based on speed
        float playerSpeed = playerController.PlayerVelocity.magnitude;
        if (playerSpeed > playerSpeedThreshold)
        {
            float dynamicForwardForceMultiplier = Mathf.Min(forwardForceMultiplier * (playerSpeed / playerSpeedThreshold), maxForwardForce);
            Vector3 forwardForce = player.transform.forward * dynamicForwardForceMultiplier;
            objectRigidbody.AddForce(forwardForce, ForceMode.VelocityChange);
        }

        // Calculate mouse movement and apply rotational force
        Vector3 mouseMovement = Input.mousePosition - previousMousePosition;
        if (mouseMovement.magnitude > movementThreshold)
        {
            Vector3 rotationalForce = new Vector3(mouseMovement.y, -mouseMovement.x, 0) * rotationalForceMultiplier;
            objectRigidbody.AddTorque(rotationalForce, ForceMode.VelocityChange);
        }

        // Debugging: Log forces for troubleshooting
        Debug.Log("Object Velocity: " + currentVelocity);
        Debug.Log("Player Speed: " + playerSpeed);
        Debug.Log("Mouse Movement Force: " + mouseMovement);
    }

    private void FixedUpdate()
    {
        if (objectGrabPointTransform != null)
        {
            float lerpSpeed = 10f;
            Vector3 targetPos = objectGrabPointTransform.position;

            // Ensure the object is not placed below the player's feet
            if (targetPos.y < playerCollider.bounds.min.y)
            {
                targetPos.y = playerCollider.bounds.min.y;
            }

            // Calculate the current velocity based on position changes
            currentVelocity = (transform.position - previousObjectPosition) / Time.fixedDeltaTime;

            // Move the object to the target position
            objectRigidbody.MovePosition(Vector3.Lerp(transform.position, targetPos, Time.fixedDeltaTime * lerpSpeed));

            // Update previous position
            previousObjectPosition = transform.position;
        }

        // Update the previous mouse position
        previousMousePosition = Input.mousePosition;
    }
}
