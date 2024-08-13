using UnityEngine;
using DG.Tweening;

public class BubbleFloat : MonoBehaviour
{
    public float floatRadius = 0.5f; // Radius of the floating motion
    public float floatDurationMin = 2f; // Minimum duration of a float segment
    public float floatDurationMax = 4f; // Maximum duration of a float segment
    public float startDelay = 0f; // Optional delay before starting the animation

    private Vector3 originalLocalPosition; // Original local position of the GameObject
    private Sequence floatSequence; // Reference to the DOTween sequence

    void Start()
    {
        originalLocalPosition = transform.localPosition; // Store the original local position

        // Start the floating animation with an optional delay
        Invoke(nameof(FloatAround), startDelay);
    }

    void FloatAround()
    {
        // Check if the object is still valid before starting the tween
        if (transform == null)
        {
            Debug.LogWarning("Transform is null, aborting tween.");
            return;
        }

        // Create a sequence for the floating motion
        floatSequence = DOTween.Sequence();

        // Add random floating motions to the sequence
        for (int i = 0; i < 4; i++)
        {
            float duration = Random.Range(floatDurationMin, floatDurationMax);
            Vector3 randomPosition = originalLocalPosition + RandomCirclePosition();
            floatSequence.Append(transform.DOLocalMove(randomPosition, duration).SetEase(Ease.InOutSine));
        }

        // Loop the sequence indefinitely
        floatSequence.SetLoops(-1, LoopType.Yoyo);
    }

    Vector3 RandomCirclePosition()
    {
        float angle = Random.Range(0f, Mathf.PI * 2);
        return new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * floatRadius;
    }

    void OnDestroy()
    {
        // Kill the DOTween sequence if the object is destroyed
        if (floatSequence != null && floatSequence.IsActive())
        {
            floatSequence.Kill();
        }
    }

    void OnDisable()
    {
        // Also kill the sequence if the object is disabled (e.g., during scene transitions)
        if (floatSequence != null && floatSequence.IsActive())
        {
            floatSequence.Kill();
        }
    }
}
