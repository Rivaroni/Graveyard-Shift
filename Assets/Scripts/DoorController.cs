using UnityEngine;

public class DoorController : MonoBehaviour
{
    public GameObject door;
    public float openRot, closeRot, normalSpeed = 5f, sprintSpeed = 8f;
    public bool opening;
    public Camera playerCamera;
    public float maxInteractAngle = 45f; // Maximum angle to allow interaction

    private Collider playerCollider;
    private float currentOpenRot;
    private bool playerIsInRange = false;
    private EvolveGames.PlayerController playerController; // Reference to the player controller to check sprinting state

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
        if (playerIsInRange && Input.GetKeyDown(KeyCode.E) && IsDoorInGeneralView())
        {
            ToggleDoorDirection();
            opening = !opening;
        }

        float currentSpeed = playerController.isRunning ? sprintSpeed : normalSpeed; // Use sprint speed if player is sprinting

        if (opening)
            RotateTowards(currentOpenRot, currentSpeed);
        else
            RotateTowards(closeRot, currentSpeed);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other == playerCollider)
        {
            playerIsInRange = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other == playerCollider)
        {
            playerIsInRange = false;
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
        Vector3 playerPosition = playerCamera.transform.position;
        Vector3 doorPosition = door.transform.position;
        Vector3 toPlayer = (playerPosition - doorPosition).normalized;
        Vector3 crossProduct = Vector3.Cross(door.transform.forward, toPlayer);
        float directionModifier = (crossProduct.y > 0) ? 1 : -1;
        currentOpenRot = openRot * directionModifier;
    }

    private float NormalizeAngle(float angle)
    {
        angle = angle % 360f;
        if (angle < 0)
            angle += 360f;
        return angle;
    }

    private bool IsDoorInGeneralView()
    {
        Vector3 toDoor = (door.transform.position - playerCamera.transform.position).normalized;
        float angleToDoor = Vector3.Angle(playerCamera.transform.forward, toDoor);
        return angleToDoor <= maxInteractAngle;
    }
}
