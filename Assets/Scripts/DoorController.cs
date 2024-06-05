using UnityEngine;

public class DoorController : MonoBehaviour
{
    public GameObject door;
    public float openRot, closeRot, speed;
    public bool opening;
    public Camera playerCamera;

    private Collider playerCollider;
    private float currentOpenRot;
    private bool playerIsInRange = false;

    private void Start()
    {
        playerCollider = GameObject.FindWithTag("Player").GetComponent<Collider>();
        currentOpenRot = openRot;
    }

    private void Update()
    {
        if (playerIsInRange && Input.GetKeyDown(KeyCode.E))
        {
            ToggleDoorDirection();
            opening = !opening;
        }

        if (opening)
            RotateTowards(currentOpenRot);
        else
            RotateTowards(closeRot);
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

    void RotateTowards(float targetAngle)
    {
        Vector3 currentRot = door.transform.localEulerAngles;
        float currentAngleY = NormalizeAngle(currentRot.y);
        float normalizedTargetAngle = NormalizeAngle(targetAngle);
        float delta = Mathf.DeltaAngle(currentAngleY, normalizedTargetAngle);
        if (Mathf.Abs(delta) > 0.01)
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
        angle = angle % 360;
        if (angle < 0)
            angle += 360;
        return angle;
    }
}
