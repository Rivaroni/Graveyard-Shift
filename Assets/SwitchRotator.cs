using UnityEngine;
using DG.Tweening;

public class SwitchRotator : MonoBehaviour
{
    [SerializeField] private float onSwitchAngle = 90f; // The X rotation value for the on switch
    [SerializeField] private float offSwitchAngle = 0f; // The X rotation value for the off switch
    [SerializeField] private float rotationDuration = 0.5f; // Duration for the rotation animation

    private Tween activeTween; // Reference to the active tween
    private Vector3 initialRotation; // To store the initial rotation

    private void Start()
    {
        // Store the initial local rotation
        initialRotation = transform.localEulerAngles;
    }

    // Method to rotate to the on switch angle
    public void RotateToOnSwitch()
    {
        RotateToAngle(onSwitchAngle);
    }

    // Method to rotate to the off switch angle
    public void RotateToOffSwitch()
    {
        RotateToAngle(offSwitchAngle);
    }

    // Internal method to handle the rotation using DoTween
    private void RotateToAngle(float targetAngle)
    {
        if (activeTween != null && activeTween.IsActive())
        {
            activeTween.Kill();
        }

        // Snap to the nearest target position
        float currentXAngle = transform.localEulerAngles.x;
        float distanceToOn = Mathf.Abs(currentXAngle - onSwitchAngle);
        float distanceToOff = Mathf.Abs(currentXAngle - offSwitchAngle);

        float snapAngle = distanceToOn < distanceToOff ? onSwitchAngle : offSwitchAngle;
        transform.localEulerAngles = new Vector3(snapAngle, initialRotation.y, initialRotation.z);

        // Use the initial rotation for calculation
        Vector3 targetRotation = new Vector3(targetAngle, initialRotation.y, initialRotation.z);
        activeTween = transform.DOLocalRotate(targetRotation, rotationDuration).SetEase(Ease.InOutSine);
    }
}
