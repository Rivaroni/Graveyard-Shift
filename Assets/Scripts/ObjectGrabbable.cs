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

    [Header("Movement / Throw Settings")]
    [SerializeField] private float forwardForceMultiplier = 0.5f;   // Multiplier for forward force on drop
    [SerializeField] private float rotationalForceMultiplier = 0.5f; // Multiplier for rotational force on drop
    [SerializeField] private float movementThreshold = 0.1f; // Threshold for mouse movement
    [SerializeField] private float playerSpeedThreshold = 3.0f; // Speed threshold for applying forward force
    [SerializeField] private float maxForwardForce = 10f;   // Max forward force applied

    [Header("Position Smoothing")]
    [SerializeField] private float lerpSpeed = 10f;  // Speed for lerping to grab point
    [SerializeField] private float grabDrag = 5.0f;  // Drag value when object is grabbed
    [SerializeField] private float dropDrag = 0.5f;  // Drag value when object is dropped

    [Header("Audio")]
    [SerializeField] private string soundBaseName = "default"; // Base name for the SFX
    public float audioVolume = 0.2f;

    [Header("Wall Clipping Prevention")]
    [Tooltip("Use a sphere cast when moving the object to avoid clipping walls.")]
    [SerializeField] private bool preventWallClipping = true;
    [Tooltip("Radius used in the sphere cast. Should roughly match your collider radius.")]
    [SerializeField] private float sphereCastRadius = 0.3f;
    [SerializeField] private LayerMask collisionLayers = ~0; // Which layers to check for collisions

    [Tooltip("After moving, we check if we're overlapping walls. If so, we push out via ComputePenetration.")]
    [SerializeField] private bool resolvePenetrations = true;
    [SerializeField] private float overlapSphereRadius = 0.3f; 
    [Tooltip("Max colliders to fetch in OverlapSphere. Adjust if you have many potential overlaps.")]
    [SerializeField] private int overlapBufferSize = 10;

    public string questId; // optional quest ID

    private void Awake()
    {
        objectRigidbody = GetComponent<Rigidbody>();
        objectRigidbody.interpolation = RigidbodyInterpolation.Interpolate;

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
        if (objectRigidbody == null || playerCollider == null) return;

        this.objectGrabPointTransform = objectGrabPointTransform;

        // Make kinematic to remove physics-based jitter
        objectRigidbody.isKinematic = true;
        objectRigidbody.useGravity = false;

        // Ignore collisions with player
        if (thisCollider && playerCollider)
        {
            Physics.IgnoreCollision(thisCollider, playerCollider, true);
        }

        objectRigidbody.drag = grabDrag;
        objectRigidbody.angularDrag = grabDrag;

        // Reset positions for velocity tracking
        previousObjectPosition = transform.position;
        previousMousePosition = Input.mousePosition;

        // SFX
        if (audioSource != null && !string.IsNullOrEmpty(soundBaseName))
        {
            audioSource.pitch = Random.Range(0.8f, 1.2f);
            AudioManager.Instance.PlaySFXOneShotFromSource($"sfx_{soundBaseName}grab", audioSource, audioVolume);
        }
    }

    public void Drop()
    {
        if (objectRigidbody == null || playerCollider == null || playerController == null) return;

        objectGrabPointTransform = null;

        // Re-enable normal physics
        objectRigidbody.isKinematic = false;
        objectRigidbody.useGravity = true;

        if (thisCollider && playerCollider)
        {
            Physics.IgnoreCollision(thisCollider, playerCollider, false);
        }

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
    }

    private void FixedUpdate()
    {
        if (objectGrabPointTransform != null)
        {
            // track velocity from last frame
            Vector3 currentPos = transform.position;
            currentVelocity = (currentPos - previousObjectPosition) / Time.fixedDeltaTime;
            previousObjectPosition = currentPos;

            // Move object toward grab point
            Vector3 desiredPos = objectGrabPointTransform.position;

            if (preventWallClipping)
            {
                // Spherecast from currentPos => desiredPos
                Vector3 direction = desiredPos - currentPos;
                float distance = direction.magnitude;
                if (distance > 0.0001f)
                {
                    direction.Normalize();
                    RaycastHit hit;
                    if (Physics.SphereCast(
                            currentPos, 
                            sphereCastRadius, 
                            direction, 
                            out hit, 
                            distance, 
                            collisionLayers, 
                            QueryTriggerInteraction.Ignore))
                    {
                        // clamp
                        desiredPos = hit.point - direction * sphereCastRadius;
                    }
                }
            }

            // do the actual Move
            objectRigidbody.MovePosition(
                Vector3.Lerp(currentPos, desiredPos, Time.fixedDeltaTime * lerpSpeed)
            );

            // Optionally also resolve overlap if we are embedded
            if (resolvePenetrations && thisCollider != null)
            {
                ResolvePenetrations();
            }
        }
    }

    private void ResolvePenetrations()
    {
        // Overlap sphere around the object
        Collider[] overlaps = new Collider[10];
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
                // push us out
                transform.position += direction * distance;

                // If needed, also do a MovePosition so rigidbody sees it
                objectRigidbody.MovePosition(transform.position);
            }
        }
    }

    private void Update()
    {
        if (objectGrabPointTransform != null)
        {
            previousMousePosition = Input.mousePosition;
        }
    }
}
