using UnityEngine;
using DG.Tweening;

public class ModularRotation : MonoBehaviour
{
    public bool rotateOnX = false;  // Toggle to rotate on the X axis
    public bool rotateOnY = false;  // Toggle to rotate on the Y axis
    public bool rotateOnZ = false;  // Toggle to rotate on the Z axis
    public float rotationSpeed = 360f;  // Speed of the rotation

    void Start()
    {
        StartRotation();
    }

    void StartRotation()
    {
        // Determine the rotation vector based on the selected axes
        Vector3 rotationVector = new Vector3(
            rotateOnX ? rotationSpeed : 0f,
            rotateOnY ? rotationSpeed : 0f,
            rotateOnZ ? rotationSpeed : 0f
        );

        // Start the infinite rotation using DOTween
        transform.DORotate(rotationVector, 1f, RotateMode.LocalAxisAdd)
            .SetEase(Ease.Linear)
            .SetLoops(-1, LoopType.Incremental);
    }
}
