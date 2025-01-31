using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ObjectGrabbable : MonoBehaviour
{
    private Rigidbody objectRigidbody;
    private Transform objectGrabPointTransform;
    private Collider playerCollider; 
    private EvolveGames.PlayerController playerController;
    private Vector3 previousObjectPosition;
    private Vector3 previousMousePosition;
    private Vector3 currentVelocity;
    private GameObject player;
    private AudioSource audioSource;
    private Collider thisCollider; // Our object's collider
    private ConfigurableJoint grabJoint; // Correctly typed as ConfigurableJoint

    [Header("Movement / Throw Settings")]
    [SerializeField] private float forwardForceMultiplier = 0.5f;   // Multiplier for forward force on drop
    [SerializeField] private float rotationalForceMultiplier = 0.5f; // Multiplier for rotational force on drop
    [SerializeField] private float movementThreshold = 0.1f; // Threshold for mouse movement
    [SerializeField] private float playerSpeedThreshold = 3.0f; // Speed threshold for applying forward force
    [SerializeField] private float maxForwardForce = 10f;   // Max forward force applied

    [Header("Joint Settings")]
    [SerializeField] private float jointSpring = 300f; // Adjusted for stability
    [SerializeField] private float jointDamper = 30f;  // Adjusted for stability
    [SerializeField] private float jointMaxForce = 1000f;

    [Header("Position Smoothing")]
    [SerializeField] private float lerpSpeed = 10f;  // Speed for lerping to grab point
    [SerializeField] private float grabDrag = 2.0f;  // Adjusted for smoother movement
    [SerializeField] private float dropDrag = 0.5f;  // Drag value when object is dropped

    [Header("Audio")]
    [SerializeField] private string soundBaseName = "default"; // Base name for the SFX
    public float audioVolume = 0.2f;
        [SerializeField] private LayerMask collisionLayers = (1 << 0) | (1 << 8) | (1 << 9); // Which layers to check for collisions

    [Header("Teleportation Settings")]
    [Tooltip("Minimum distance from the player before teleporting when stuck.")]
    [SerializeField] private float teleportDistanceFromPlayer = 5.0f; // New field for teleportation distance

    [Header("Wall Clipping Prevention")]
    [Tooltip("Use a sphere cast when moving the object to avoid clipping walls.")]
    [SerializeField] private bool preventWallClipping = true;
    [Tooltip("Radius used in the sphere cast. Should roughly match your collider radius.")]
    [SerializeField] private float sphereCastRadius = 0.3f;
    // Removed collisionLayers as per your request
    // [SerializeField] private LayerMask collisionLayers = (1 << 0) | (1 << 8) | (1 << 9); // Which layers to check for collisions

    [Tooltip("After moving, we check if we're overlapping walls. If so, we push out via ComputePenetration.")]
    [SerializeField] private bool resolvePenetrations = true;
    [SerializeField] private float overlapSphereRadius = 0.3f; 
    [Tooltip("Max colliders to fetch in OverlapSphere. Adjust if you have many potential overlaps.")]
    [SerializeField] private int overlapBufferSize = 10;

    public string questId; // optional quest ID

    // Variables for Stuck Detection
    private float stuckTimer = 0f;
    [SerializeField] private float stuckThreshold = 0.5f; // Increased for better stability
    [SerializeField] private float distanceThreshold = 0.05f; // Minimum distance change to consider as moving
    private float lastDistance = 0f;

    private void Awake()
    {
        objectRigidbody = GetComponent<Rigidbody>();
        if (objectRigidbody == null)
        {
            Debug.LogError($"No Rigidbody found on {gameObject.name}.");
            return;
        }

        objectRigidbody.interpolation = RigidbodyInterpolation.Interpolate;
        objectRigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        thisCollider = GetComponent<Collider>(); // We'll need our own collider
        if (!thisCollider)
        {
            Debug.LogWarning($"No collider found on {name}. ComputePenetration needs one.");
        }

        // Find the player
        player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            playerCollider = player.GetComponent<Collider>(); 
            playerController = player.GetComponent<EvolveGames.PlayerController>();
        }
        else
        {
            Debug.LogError("Player not found. Ensure the player has the 'Player' tag.");
        }

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            Debug.LogWarning($"No AudioSource component found on '{gameObject.name}'.");
        }
    }

    public void Grab(Transform objectGrabPointTransform)
    {
        Debug.Log($"Attempting to grab {gameObject.name}");

        if (objectRigidbody == null || playerCollider == null)
        {
            Debug.LogWarning("Cannot grab: Missing Rigidbody or playerCollider.");
            return;
        }

        this.objectGrabPointTransform = objectGrabPointTransform;

        // Ensure the grab point has a Rigidbody
        Rigidbody grabPointRigidbody = objectGrabPointTransform.GetComponent<Rigidbody>();
        if (grabPointRigidbody == null)
        {
            grabPointRigidbody = objectGrabPointTransform.gameObject.AddComponent<Rigidbody>();
            grabPointRigidbody.isKinematic = true;
            grabPointRigidbody.useGravity = false;
            Debug.Log($"Added Rigidbody to grab point {objectGrabPointTransform.name}.");
        }

        // Create a ConfigurableJoint to handle the grab
        grabJoint = gameObject.AddComponent<ConfigurableJoint>();
        grabJoint.connectedBody = grabPointRigidbody;

        // Disable auto-configure to manually set anchors
        grabJoint.autoConfigureConnectedAnchor = false;

        // Set anchors to zero
        grabJoint.anchor = Vector3.zero;
        grabJoint.connectedAnchor = Vector3.zero;

        // Configure joint to allow smooth linear movement
        grabJoint.xMotion = ConfigurableJointMotion.Free;
        grabJoint.yMotion = ConfigurableJointMotion.Free;
        grabJoint.zMotion = ConfigurableJointMotion.Free;

        // Configure joint to allow rotational movement with controlled settings
        grabJoint.angularXMotion = ConfigurableJointMotion.Free;
        grabJoint.angularYMotion = ConfigurableJointMotion.Free;
        grabJoint.angularZMotion = ConfigurableJointMotion.Free;

        // Configure Joint Drives for smooth following
        JointDrive jointDrive = new JointDrive
        {
            positionSpring = jointSpring,   // Adjusted for smoothness
            positionDamper = jointDamper,   // Adjusted for smoothness
            maximumForce = jointMaxForce
        };

        grabJoint.xDrive = jointDrive;
        grabJoint.yDrive = jointDrive;
        grabJoint.zDrive = jointDrive;

        // Configure Angular Drives with lower spring and damper to prevent oscillations
        JointDrive angularDrive = new JointDrive
        {
            positionSpring = jointSpring * 0.5f, // Lower spring for rotation
            positionDamper = jointDamper * 0.5f, // Lower damper for rotation
            maximumForce = jointMaxForce
        };

        grabJoint.angularXDrive = angularDrive;
        grabJoint.angularYZDrive = angularDrive;

        // Optionally, set the target rotation to maintain initial orientation
        grabJoint.targetRotation = Quaternion.identity;

        // Set joint constraints
        grabJoint.massScale = 1f;
        grabJoint.connectedMassScale = 1f;

        // Ignore collisions with player
        if (thisCollider && playerCollider)
        {
            Physics.IgnoreCollision(thisCollider, playerCollider, true);
        }

        // Adjust Rigidbody drag for smoother movement
        objectRigidbody.drag = grabDrag;
        objectRigidbody.angularDrag = grabDrag;

        // Optional: Freeze rotation to further prevent glitches
        // objectRigidbody.constraints = RigidbodyConstraints.FreezeRotation;

        // Reset positions for velocity tracking
        previousObjectPosition = transform.position;
        previousMousePosition = Input.mousePosition;

        // Initialize lastDistance for stuck detection
        lastDistance = Vector3.Distance(transform.position, objectGrabPointTransform.position);

        // SFX
        if (audioSource != null && !string.IsNullOrEmpty(soundBaseName))
        {
            audioSource.pitch = Random.Range(0.8f, 1.2f);
            AudioManager.Instance.PlaySFXOneShotFromSource($"sfx_{soundBaseName}grab", audioSource, audioVolume);
        }

        Debug.Log($"Grabbed {gameObject.name} with joint to {objectGrabPointTransform.name}.");
    }

    public void Drop()
    {
        if (objectRigidbody == null || playerCollider == null || playerController == null)
        {
            Debug.LogWarning("Cannot drop: Missing Rigidbody, playerCollider, or playerController.");
            return;
        }

        objectGrabPointTransform = null;

        // Remove the joint to release the object
        if (grabJoint != null)
        {
            Destroy(grabJoint);
            grabJoint = null;
        }

        // Re-enable normal physics
        objectRigidbody.isKinematic = false;
        objectRigidbody.useGravity = true;

        // Re-enable collisions with player
        if (thisCollider && playerCollider)
        {
            Physics.IgnoreCollision(thisCollider, playerCollider, false);
        }

        // Reset Rigidbody drag
        objectRigidbody.drag = dropDrag;
        objectRigidbody.angularDrag = dropDrag;

        // Apply final velocity
        objectRigidbody.velocity = currentVelocity;

        // Additional forward force from player movement
        float playerSpeed = playerController.PlayerVelocity.magnitude;
        if (playerSpeed > playerSpeedThreshold)
        {
            float dynamicForwardForceMult = Mathf.Min(
                forwardForceMultiplier * (playerSpeed / playerSpeedThreshold), 
                maxForwardForce
            );
            Vector3 forwardForce = player.transform.forward * dynamicForwardForceMult;
            objectRigidbody.AddForce(forwardForce, ForceMode.VelocityChange);
        }

        // Rotational force from mouse flick
        Vector3 mouseMovement = Input.mousePosition - previousMousePosition;
        if (mouseMovement.magnitude > movementThreshold)
        {
            Vector3 rotationalForce = new Vector3(mouseMovement.y, -mouseMovement.x, 0) * rotationalForceMultiplier;
            objectRigidbody.AddTorque(rotationalForce, ForceMode.VelocityChange);
        }

        // SFX
        if (audioSource != null && !string.IsNullOrEmpty(soundBaseName))
        {
            audioSource.pitch = Random.Range(0.8f, 1.2f);
            AudioManager.Instance.PlaySFXOneShotFromSource($"sfx_{soundBaseName}drop", audioSource, audioVolume);
        }

        Debug.Log($"Dropped {gameObject.name}.");
    }

    private void FixedUpdate()
    {
        if (grabJoint != null)
        {
            // Track velocity from last frame
            Vector3 currentPos = transform.position;
            currentVelocity = (currentPos - previousObjectPosition) / Time.fixedDeltaTime;
            previousObjectPosition = currentPos;

            // Calculate current distance to grab point
            float currentDistance = Vector3.Distance(transform.position, objectGrabPointTransform.position);

            // Check if the object is moving closer to the grab point
            if (currentDistance < lastDistance - distanceThreshold)
            {
                // Object is moving closer
                stuckTimer = 0f;
            }
            else
            {
                // Object is not moving closer
                stuckTimer += Time.fixedDeltaTime;
            }

            // Update lastDistance
            lastDistance = currentDistance;

            // Check if the object has been stuck for longer than the threshold
            if (stuckTimer > stuckThreshold)
            {
                // Calculate distance from the player
                float distanceToPlayer = Vector3.Distance(transform.position, player.transform.position);

                // Only teleport if the object is stuck and far from the player
                if (distanceToPlayer > teleportDistanceFromPlayer)
                {
                    Debug.LogWarning($"Object {gameObject.name} is stuck and far from the player. Teleporting to grab point.");
                    TeleportToGrabPoint();
                }

                // Reset the stuck timer regardless
                stuckTimer = 0f;
            }

            // Resolve overlap if necessary
            if (resolvePenetrations && thisCollider != null)
            {
                ResolvePenetrations();
            }

            // Optional: Uncomment the line below for detailed debugging
            // Debug.Log($"Object Position: {transform.position}, Velocity: {currentVelocity}, Distance: {currentDistance}, StuckTimer: {stuckTimer}, DistanceToPlayer: {distanceToPlayer}");
        }
    }

    private void TeleportToGrabPoint()
    {
        if (objectGrabPointTransform == null)
        {
            Debug.LogError("Cannot teleport: Grab point transform is null.");
            return;
        }

        // Log before teleporting
        Debug.Log($"Teleporting {gameObject.name} to grab point {objectGrabPointTransform.name}.");

        // Set the object's position to the grab point's position
        objectRigidbody.MovePosition(objectGrabPointTransform.position);
        objectRigidbody.MoveRotation(objectGrabPointTransform.rotation);

        // Optionally, reset velocity to prevent sudden movements
        objectRigidbody.velocity = Vector3.zero;
        objectRigidbody.angularVelocity = Vector3.zero;

        Debug.Log($"Teleported {gameObject.name} to grab point {objectGrabPointTransform.name}.");
    }

    private void ResolvePenetrations()
    {
//        Debug.Log("Resolving penetrations");
        // Overlap sphere around the object
        Collider[] overlaps = new Collider[overlapBufferSize];
        int count = Physics.OverlapSphereNonAlloc(transform.position, overlapSphereRadius, overlaps, collisionLayers, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            Collider c = overlaps[i];
            if (c == null) continue;
            if (c == thisCollider || c == playerCollider) continue; // skip self and player

            Vector3 direction;
            float distance;
            // Compute penetration
            bool penetrated = Physics.ComputePenetration(
                thisCollider, transform.position, transform.rotation,
                c, c.transform.position, c.transform.rotation,
                out direction, out distance);

            if (penetrated && distance > 0f)
            {
                // Push the object out along the penetration direction
                Vector3 push = direction * distance;
                transform.position += push;

                // Apply to Rigidbody
                objectRigidbody.MovePosition(transform.position);
            }
        }
    }

    private void Update()
    {
        if (grabJoint != null)
        {
            previousMousePosition = Input.mousePosition;
        }
    }

    private void OnDrawGizmos()
    {
        if (objectGrabPointTransform != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(objectGrabPointTransform.position, 0.2f);
        }

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, 0.2f);
    }
}
