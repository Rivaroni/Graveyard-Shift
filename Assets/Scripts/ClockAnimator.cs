using UnityEngine;

public class ClockAnimator : MonoBehaviour
{
    public Transform hourHand;
    public Transform minuteHand;
    public float totalDurationInMinutes = 10f; // The duration of the game in minutes

    public void UpdateClock(float elapsedTime)
    {
        // Calculate the fraction of the total duration that has passed
        float fractionOfDay = elapsedTime / (totalDurationInMinutes * 60f);

        // Calculate the total degrees for 10 hours (from 8 PM to 6 AM is 10 hours)
        float totalDegrees = 360f; // Full circle

        // Calculate the current rotation for hour and minute hands
        float currentHourDegrees = 125f - (totalDegrees * fractionOfDay); // Start from 125 degrees (8 PM)
        float currentMinuteDegrees = -(360f * fractionOfDay * 24f); // 24 hour rotations in a day, negative for correct direction

        // Set the rotation of the hour and minute hands along the Y axis
        hourHand.localRotation = Quaternion.Euler(0f, currentHourDegrees, 0f);
        minuteHand.localRotation = Quaternion.Euler(0f, currentMinuteDegrees, 0f);
    }
}
