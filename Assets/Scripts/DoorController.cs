using System.Collections;
using UnityEngine;

public enum DoorOpener
{
    None,
    Player,
    AI
}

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
    [SerializeField] private bool isGlassDoor = false; // New field to determine if it's a glass door
    [SerializeField] private bool isWoodDoor = false; // New field to determine if it's a wood door
    [SerializeField] private bool isSafeDoor = false; // New field to determine if it's a safe door

    private Collider playerCollider;
    private float currentOpenRot;
    private EvolveGames.PlayerController playerController; // Reference to the player controller to check sprinting state
    public EEJumpscareManager eeJumpscareManager; // Reference to the EEJumpscareManager
    public bool triggersDutchman = false; // Boolean to check if this door triggers the Dutchman

    public bool IsOpen
    {
        get { return opening; }
    }

     public DoorOpener LastOpener { get; private set; } = DoorOpener.None;

    private void Start()
    {
        playerCollider = GameObject.FindWithTag("Player").GetComponent<Collider>();
        playerController = playerCollider.GetComponent<EvolveGames.PlayerController>(); // Assuming the PlayerController script is attached to the player
        currentOpenRot = openRot;
        normalSpeed = 5f;
        sprintSpeed = 10f;
        eeJumpscareManager = FindObjectOfType<EEJumpscareManager>();
        // Check if AudioSource is attached to the GameObject
        if (GetComponent<AudioSource>() == null)
        {
            Debug.LogError("No AudioSource component found on the GameObject.");
        }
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
        PlayRandomDoorSound(opening ? "open" : "close"); // Play the appropriate sound
        LastOpener = DoorOpener.Player;

        // Notify the EEJumpscareManager if this door triggers the Dutchman
        if (triggersDutchman && opening && eeJumpscareManager != null)
        {
            eeJumpscareManager.TriggerDutchman();
        }
    }

    public void AIInteract(Vector3 aiPosition, Vector3 aiForward)
    {
        if (!IsOpen) // Only allow interaction if the door is closed
        {
            ToggleAIDoorDirection(aiPosition, aiForward);
            opening = !opening;
            LastOpener = DoorOpener.AI;
            PlayRandomDoorSound(opening ? "open" : "close"); // Play the appropriate sound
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

    private void PlayRandomDoorSound(string action)
    {
        AudioSource audioSource = GetComponent<AudioSource>();

        if (audioSource != null)
        {
            string soundName;
            float volume = 0.1f;

            if (isGlassDoor)
            {
                soundName = $"sfx_glassdoor{action}00";
                audioSource.pitch = Random.Range(0.8f, 1.2f);
                volume = 0.9f;
                AudioManager.Instance.PlaySFXOneShotFromSource(soundName, audioSource, volume);
            }
            else if (isWoodDoor)
            {
                soundName = $"sfx_wooddoor{action}00";
                audioSource.pitch = Random.Range(0.8f, 1.2f);
                volume = 0.9f;
                AudioManager.Instance.PlaySFXOneShotFromSource(soundName, audioSource, volume);
            }
            else if (isSafeDoor)
            {
                if (action == "open")
                {
                    soundName = "sfx_safedooropen";
                    volume = 0.7f;
                    AudioManager.Instance.PlaySFXOneShotFromSource(soundName, audioSource, volume);
                }
                else if (action == "close")
                {
                    soundName = "sfx_safedoorclose";
                    volume = 0.7f;
                    AudioManager.Instance.PlaySFXOneShotFromSource(soundName, audioSource, volume);
                    StartCoroutine(PlaySafeDoorLockAfterClose(audioSource, volume, "sfx_safedoorlock"));
                }
            }
            else
            {
                int randomIndex = Random.Range(0, 3); // Assuming there are 3 clips: 00, 01, 02
                soundName = $"sfx_metaldoor{action}0{randomIndex}";
                audioSource.pitch = 1f;
                volume = 1f;
                AudioManager.Instance.PlaySFXOneShotFromSource(soundName, audioSource, volume);
            }

            //Debug.Log($"Playing sound: {soundName}"); // Debug log to indicate which clip is playing
        }
        else
        {
            Debug.LogError("No AudioSource component found on the GameObject.");
        }
    }

    private IEnumerator PlaySafeDoorLockAfterClose(AudioSource audioSource, float volume, string nextSoundName)
    {
        yield return new WaitForSeconds(0.8f);
        AudioManager.Instance.PlaySFXOneShotFromSource(nextSoundName, audioSource, volume);
    }

    public void CloseDoor()
    {
        if (opening)
        {
            opening = false;
            PlayRandomDoorSound("close");

            // Disable all colliders attached to the door GameObject
            Collider[] colliders = door.GetComponents<Collider>();
            foreach (Collider collider in colliders)
            {
                collider.enabled = false;
            }

            // Start coroutine to re-enable colliders after 2 seconds
            StartCoroutine(ReenableColliders());
        }
    }


    private IEnumerator ReenableColliders()
    {
        yield return new WaitForSeconds(1f);

        // Re-enable all colliders attached to the door GameObject
        Collider[] colliders = door.GetComponents<Collider>();
        foreach (Collider collider in colliders)
        {
            collider.enabled = true;
        }
    }

}
