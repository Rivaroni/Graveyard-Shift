using UnityEngine;
using DG.Tweening;

public class SwitchRotator : MonoBehaviour
{
    [SerializeField] private float onSwitchAngle = -40f; // The X rotation value for the on switch
    [SerializeField] private float offSwitchAngle = -105f; // The X rotation value for the off switch
    [SerializeField] private float rotationDuration = 0.5f; // Duration for the rotation animation

    private Tween activeTween; // Reference to the active tween
    private bool isOn = true; // Track the current state of the switch

    private void Start()
    {
        // Normalize the initial angles
        onSwitchAngle = NormalizeAngle(onSwitchAngle);
        offSwitchAngle = NormalizeAngle(offSwitchAngle);
    }

    // Method to toggle the switch rotation
    public void ToggleSwitch()
    {
        // Prevent starting a new rotation if one is already in progress
        if (activeTween != null && activeTween.IsActive())
        {
            return;
        }

        float targetAngle = isOn ? offSwitchAngle : onSwitchAngle;

        // Toggle the state
        isOn = !isOn;

        // Perform the rotation using DoTween
        Vector3 targetRotation = new Vector3(targetAngle, transform.localEulerAngles.y, transform.localEulerAngles.z);
        activeTween = transform.DOLocalRotate(targetRotation, rotationDuration)
            .SetEase(Ease.InOutSine)
            .OnComplete(() => {
                // Ensure the rotation is exactly at the target angle after the tween completes
                transform.localEulerAngles = new Vector3(targetAngle, transform.localEulerAngles.y, transform.localEulerAngles.z);
            });
    }

    // Normalize the angle to be within 0 to 360 degrees
    private float NormalizeAngle(float angle)
    {
        angle = angle % 360;
        if (angle < 0)
        {
            angle += 360;
        }
        return angle;
    }
}
