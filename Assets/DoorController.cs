using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DoorController : MonoBehaviour
{
    public GameObject door;
    public float openRot, closeRot, speed;
    public bool opening;

    private Collider playerCollider;
    private float currentOpenRot;

    private void Start()
    {
        playerCollider = GameObject.FindWithTag("Player").GetComponent<Collider>();
        currentOpenRot = openRot;
    }

    private void Update()
    {
        if (IsPlayerInRange() && Input.GetKeyDown(KeyCode.E))
        {
            ToggleDoorDirection();
            opening = !opening;
        }

        if (opening)
            RotateTowards(currentOpenRot);
        else
            RotateTowards(closeRot);
    }

    private void RotateTowards(float targetAngle)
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

    private bool IsPlayerInRange()
    {
        return playerCollider.bounds.Intersects(GetComponent<Collider>().bounds);
    }

    private void ToggleDoorDirection()
    {
        Vector3 playerPosition = playerCollider.transform.position;
        Vector3 doorPosition = door.transform.position;
        Vector3 toPlayer = (playerPosition - doorPosition).normalized;
        Vector3 crossProduct = Vector3.Cross(door.transform.forward, toPlayer);

        // Determine the direction to open based on the cross product
        float directionModifier = (crossProduct.y > 0) ? 1 : -1;

        // Update currentOpenRot based on the player's position relative to the door
        currentOpenRot = openRot * directionModifier; // Dynamically assign the open rotation
    }

    private float NormalizeAngle(float angle)
    {

        angle = angle % 360;
        if (angle < 0)
            angle += 360;
        return angle;
    }
}
