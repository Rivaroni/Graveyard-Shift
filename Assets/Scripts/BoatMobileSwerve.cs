using UnityEngine;
using DG.Tweening;

public class BoatmobileSwerve : MonoBehaviour
{
    public float swerveAmountX = 2f; // The maximum distance to swerve left/right
    public float swerveAmountZ = 1f; // The maximum distance to move forward/backward
    public float minSwerveDuration = 1f; // Minimum duration of one swerve
    public float maxSwerveDuration = 3f; // Maximum duration of one swerve
    public float baseYRotation = -90f; // The Y-axis rotation for looking straight ahead
    public float tiltAmountZ = 10f; // The maximum tilt angle on the Z-axis when swerving
    public float maxYRotationOffset = 15f; // The maximum Y-axis rotation offset when swerving
    public float resetDuration = 1.5f; // Duration to reset back to the center

    void Start()
    {
        StartSwerveAnimation();
    }

    void StartSwerveAnimation()
    {
        // Create a sequence for swerving left and right
        Sequence swerveSequence = DOTween.Sequence();

        // Loop the sequence indefinitely
        swerveSequence.SetLoops(-1, LoopType.Restart);

        Vector3 initialPosition = transform.position;

        for (int i = 0; i < 5; i++) // Create 5 random swerves to start with
        {
            // Randomize the swerve amount and duration
            float randomSwerveAmountX = Random.Range(-swerveAmountX, swerveAmountX);
            float randomSwerveAmountZ = Random.Range(-swerveAmountZ, swerveAmountZ);
            float randomSwerveDuration = Random.Range(minSwerveDuration, maxSwerveDuration);

            // Determine the tilt direction based on the movement direction
            float tiltDirectionZ = randomSwerveAmountX > 0 ? -tiltAmountZ : tiltAmountZ;

            // Slightly rotate the Y-axis based on the swerve direction
            float yRotationOffset = randomSwerveAmountX > 0 ? maxYRotationOffset : -maxYRotationOffset;

            // Randomize the target position within the swerve range
            Vector3 targetPosition = initialPosition + new Vector3(randomSwerveAmountX, 0, randomSwerveAmountZ);

            // Add the swerve to the sequence (moving in both X and Z directions)
            swerveSequence.Append(transform.DOMove(targetPosition, randomSwerveDuration)
                .SetEase(Ease.Linear));

            // Add the tilt (Z-axis) and slight Y-axis rotation to the sequence
            swerveSequence.Join(transform.DORotate(new Vector3(0, baseYRotation + yRotationOffset, tiltDirectionZ), randomSwerveDuration)
                .SetEase(Ease.Linear));
        }

        // After the random swerves, reset back to the center position and rotation
        swerveSequence.Append(transform.DOMove(initialPosition, resetDuration)
            .SetEase(Ease.Linear))
            .Join(transform.DORotate(new Vector3(0, baseYRotation, 0), resetDuration)
            .SetEase(Ease.Linear));
    }
}
