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
    private AudioSource audioSource; // Reference to the AudioSource component

    [SerializeField] private float forwardForceMultiplier = 0.5f; // Multiplier for the forward force
    [SerializeField] private float rotationalForceMultiplier = 0.5f; // Multiplier for the rotational force
    [SerializeField] private float movementThreshold = 0.1f; // Threshold to consider as movement
    [SerializeField] private float playerSpeedThreshold = 3.0f; // Speed threshold for applying forward force
    [SerializeField] private float maxForwardForce = 10f; // Maximum forward force applied to the object
    [SerializeField] private float lerpSpeed = 10f; // Speed for lerping the position
    [SerializeField] private float grabDrag = 5.0f; // Drag value when object is grabbed
    [SerializeField] private float dropDrag = 0.5f; // Drag value when object is dropped
    [SerializeField] private string soundBaseName = "default"; // Base name for the sound effects

    public float audioVolume = 0.2f;
    public string questId; // Optional quest ID

    private void Awake()
    {
        objectRigidbody = GetComponent<Rigidbody>();
        objectRigidbody.interpolation = RigidbodyInterpolation.Interpolate; // Enable interpolation
        player = GameObject.FindWithTag("Player");

        if (player != null)
        {
            playerCollider = player.GetComponent<Collider>(); // Find player collider by tag
            playerController = player.GetComponent<EvolveGames.PlayerController>(); // Get the PlayerController component
        }
        else
        {
            Debug.LogError("Player not found. Ensure the player has the 'Player' tag.");
        }

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            Debug.LogWarning($"No AudioSource component found on the GameObject '{gameObject.name}'.");
        }

    }

    public void Grab(Transform objectGrabPointTransform)
    {
        if (objectRigidbody == null || playerCollider == null) return;

        this.objectGrabPointTransform = objectGrabPointTransform;

        objectRigidbody.useGravity = false;
        Physics.IgnoreCollision(GetComponent<Collider>(), playerCollider, true);

        // Set drag values to minimize jittering when grabbed
        objectRigidbody.drag = grabDrag;
        objectRigidbody.angularDrag = grabDrag;

        // Initialize the previous positions
        previousObjectPosition = transform.position;
        previousMousePosition = Input.mousePosition;

        // Play grab sound effect
        if (audioSource != null && !string.IsNullOrEmpty(soundBaseName))
        {
            audioSource.pitch = Random.Range(0.8f, 1.2f);
            AudioManager.Instance.PlaySFXOneShotFromSource($"sfx_{soundBaseName}grab", audioSource, audioVolume);
        }
        else
        {
            Debug.LogWarning("Grab sound effect not played. Either AudioSource is null or soundBaseName is empty.");
        }
    }

    public void Drop()
    {
        if (objectRigidbody == null || playerCollider == null || playerController == null) return;

        this.objectGrabPointTransform = null;
        objectRigidbody.useGravity = true;
        Physics.IgnoreCollision(GetComponent<Collider>(), playerCollider, false);

        // Set drag values for natural fall
        objectRigidbody.drag = dropDrag;
        objectRigidbody.angularDrag = dropDrag;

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

        // Play drop sound effect
        if (audioSource != null && !string.IsNullOrEmpty(soundBaseName))
        {
            audioSource.pitch = Random.Range(0.8f, 1.2f);
            AudioManager.Instance.PlaySFXOneShotFromSource($"sfx_{soundBaseName}drop", audioSource, audioVolume);
        }
        else
        {
            Debug.LogWarning("Drop sound effect not played. Either AudioSource is null or soundBaseName is empty.");
        }
    }

    private void FixedUpdate()
    {
        if (objectGrabPointTransform != null)
        {
            // Calculate the current velocity based on position changes
            currentVelocity = (transform.position - previousObjectPosition) / Time.fixedDeltaTime;

            // Update previous position
            previousObjectPosition = transform.position;
        }
    }

    private void Update()
    {
        if (objectGrabPointTransform != null)
        {
            Vector3 targetPos = objectGrabPointTransform.position;

            // Ensure the object is not placed below the player's feet
            if (targetPos.y < playerCollider.bounds.min.y)
            {
                targetPos.y = playerCollider.bounds.min.y;
            }

            // Move the object to the target position smoothly
            objectRigidbody.MovePosition(Vector3.Lerp(transform.position, targetPos, Time.deltaTime * lerpSpeed));
        }

        // Update the previous mouse position
        previousMousePosition = Input.mousePosition;
    }
}
