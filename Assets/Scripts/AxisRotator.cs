using UnityEngine;

public class AxisRotator : MonoBehaviour
{
    [Header("Which axes should rotate?")]
    public bool rotateX = false;
    public bool rotateY = false;
    public bool rotateZ = false;

    [Header("Rotation speeds (degrees per second)")]
    public float speedX = 30f;
    public float speedY = 30f;
    public float speedZ = 30f;

    private bool isRotating = false;

    void Update()
    {
        if (isRotating)
        {
            // Calculate how many degrees to rotate this frame on each axis
            float x = rotateX ? speedX * Time.deltaTime : 0f;
            float y = rotateY ? speedY * Time.deltaTime : 0f;
            float z = rotateZ ? speedZ * Time.deltaTime : 0f;

            transform.Rotate(x, y, z, Space.Self); 
            // Or Space.World if you want global axes
        }
    }

    // Call this to start rotation
    public void StartRotation()
    {
        isRotating = true;
    }

    // Call this to stop rotation
    public void StopRotation()
    {
        isRotating = false;
    }
}
