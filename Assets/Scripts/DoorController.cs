using UnityEngine;

public class DoorController : MonoBehaviour
{
    [SerializeField] private string openText = "Open Door";
    [SerializeField] private string closeText = "Close Door";

    public GameObject door;
    public float openRot, closeRot, normalSpeed = 5f, sprintSpeed = 8f;
    public bool opening;
    public Camera playerCamera;
    public float maxInteractAngle = 45f; // Maximum angle to allow interaction

    [SerializeField] private bool ignorePlayerDirection = false; // New field to ignore player's direction
    [SerializeField] private bool useZDirection = false; // New field to use Z direction for calculating door direction

    private Collider playerCollider;
    private float currentOpenRot;
    private EvolveGames.PlayerController playerController; // Reference to the player controller to check sprinting state

    public bool IsOpen
    {
        get { return opening; }
    }

    private void Start()
    {
        playerCollider = GameObject.FindWithTag("Player").GetComponent<Collider>();
        playerController = playerCollider.GetComponent<EvolveGames.PlayerController>(); // Assuming the PlayerController script is attached to the player
        currentOpenRot = openRot;
        normalSpeed = 5f;
        sprintSpeed = 10f;
    }

    private void Update()
    {
        float currentSpeed = playerController.isRunning ? sprintSpeed : normalSpeed; // Use sprint speed if player is sprinting

        if (opening)
            RotateTowards(currentOpenRot, currentSpeed);
        else
            RotateTowards(closeRot, currentSpeed);
    }

    public void Interact()
    {
        ToggleDoorDirection();
        opening = !opening;
        PlayRandomDoorSound(opening ? "sfx_metaldooropen" : "sfx_metaldoorclose"); // Play the appropriate sound
    }

    public void AIInteract(Vector3 aiPosition, Vector3 aiForward)
    {
        if (!IsOpen) // Only allow interaction if the door is closed
        {
            ToggleAIDoorDirection(aiPosition, aiForward);
            opening = !opening;
            PlayRandomDoorSound(opening ? "sfx_metaldooropen" : "sfx_metaldoorclose"); // Play the appropriate sound
        }
    }

    void RotateTowards(float targetAngle, float speed)
    {
        Vector3 currentRot = door.transform.localEulerAngles;
        float currentAngleY = NormalizeAngle(currentRot.y);
        float normalizedTargetAngle = NormalizeAngle(targetAngle);
        float delta = Mathf.DeltaAngle(currentAngleY, normalizedTargetAngle);
        if (Mathf.Abs(delta) > 0.01f)
        {
            float newAngleY = currentAngleY + delta * speed * Time.deltaTime;
            door.transform.localEulerAngles = new Vector3(currentRot.x, newAngleY, currentRot.z);
        }
    }

    void ToggleDoorDirection()
    {
        if (!ignorePlayerDirection)
        {
            if (useZDirection)
            {
                UseZDirectionToToggle();
            }
            else
            {
                UseRegularToggle();
            }
        }
        else
        {
            currentOpenRot = openRot;
        }
    }

    void ToggleAIDoorDirection(Vector3 aiPosition, Vector3 aiForward)
    {
        if (!ignorePlayerDirection)
        {
            if (useZDirection)
            {
                UseZDirectionToToggle(aiPosition, aiForward);
            }
            else
            {
                UseRegularToggle(aiPosition, aiForward);
            }
        }
        else
        {
            currentOpenRot = openRot;
        }
    }

    void UseRegularToggle()
    {
        Vector3 playerPosition = playerCamera.transform.position;
        Vector3 doorPosition = door.transform.position;
        Vector3 toPlayer = (playerPosition - doorPosition).normalized;
        Vector3 crossProduct = Vector3.Cross(door.transform.forward, toPlayer);
        float directionModifier = (crossProduct.y > 0) ? 1 : -1;
        currentOpenRot = openRot * directionModifier;
    }

    void UseRegularToggle(Vector3 aiPosition, Vector3 aiForward)
    {
        Vector3 doorPosition = door.transform.position;
        Vector3 toAI = (aiPosition - doorPosition).normalized;
        Vector3 crossProduct = Vector3.Cross(door.transform.forward, toAI);
        float directionModifier = (crossProduct.y > 0) ? 1 : -1;
        currentOpenRot = openRot * directionModifier;
    }

    void UseZDirectionToToggle()
    {
        Vector3 playerPosition = playerCamera.transform.position;
        Vector3 doorPosition = door.transform.position;
        Vector3 toPlayer = (playerPosition - doorPosition).normalized;

        float dotProductX = Vector3.Dot(door.transform.right, toPlayer);
        float dotProductZ = Vector3.Dot(door.transform.forward, toPlayer);

        float directionModifier;

        if (Mathf.Abs(dotProductX) > Mathf.Abs(dotProductZ))
        {
            directionModifier = (dotProductX > 0) ? 1 : -1;
        }
        else
        {
            directionModifier = (dotProductZ > 0) ? 1 : -1;
        }

        currentOpenRot = openRot * directionModifier;
    }

    void UseZDirectionToToggle(Vector3 aiPosition, Vector3 aiForward)
    {
        Vector3 doorPosition = door.transform.position;
        Vector3 toAI = (aiPosition - doorPosition).normalized;

        float dotProductX = Vector3.Dot(door.transform.right, toAI);
        float dotProductZ = Vector3.Dot(door.transform.forward, toAI);

        float directionModifier;

        if (Mathf.Abs(dotProductX) > Mathf.Abs(dotProductZ))
        {
            directionModifier = (dotProductX > 0) ? 1 : -1;
        }
        else
        {
            directionModifier = (dotProductZ > 0) ? 1 : -1;
        }

        currentOpenRot = openRot * directionModifier;
    }

    private float NormalizeAngle(float angle)
    {
        angle = angle % 360f;
        if (angle < 0)
            angle += 360f;
        return angle;
    }

    public string GetInteractText()
    {
        return opening ? closeText : openText;
    }

    private void PlayRandomDoorSound(string soundPrefix)
    {
        int randomIndex = Random.Range(0, 3); // Assuming there are 3 clips: 00, 01, 02
        string soundName = $"{soundPrefix}0{randomIndex}";
        AudioSource audioSource = GetComponent<AudioSource>();

        if (audioSource != null)
        {
            Debug.Log($"Playing sound: {soundName}"); // Debug log to indicate which clip is playing
            AudioManager.Instance.PlaySFXOneShotFromSource(soundName, audioSource, 0.3f);
        }
        else
        {
            Debug.Log("No AudioSource component found on the GameObject.");
        }
    }


}
