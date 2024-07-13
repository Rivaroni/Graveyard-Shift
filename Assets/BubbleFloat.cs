using UnityEngine;
using DG.Tweening;

public class BubbleFloat : MonoBehaviour
{
    public float floatRadius = 0.5f; // Radius of the floating motion
    public float floatDurationMin = 2f; // Minimum duration of a float segment
    public float floatDurationMax = 4f; // Maximum duration of a float segment
    public float startDelay = 0f; // Optional delay before starting the animation

    private Vector3 originalLocalPosition; // Original local position of the GameObject

    void Start()
    {
        originalLocalPosition = transform.localPosition; // Store the original local position

        // Start the floating animation with an optional delay
        Invoke(nameof(FloatAround), startDelay);
    }

    void FloatAround()
    {
        // Create a sequence for the floating motion
        Sequence floatSequence = DOTween.Sequence();

        // Add random floating motions to the sequence
        for (int i = 0; i < 4; i++)
        {
            float duration = Random.Range(floatDurationMin, floatDurationMax);
            floatSequence.Append(transform.DOLocalMove(originalLocalPosition + RandomCirclePosition(), duration).SetEase(Ease.InOutSine));
        }

        // Ease back to the original position before starting the next loop
        floatSequence.Append(transform.DOLocalMove(originalLocalPosition, Random.Range(floatDurationMin, floatDurationMax)).SetEase(Ease.InOutSine));

        // Loop the sequence indefinitely
        floatSequence.SetLoops(-1, LoopType.Restart);
    }

    Vector3 RandomCirclePosition()
    {
        float angle = Random.Range(0f, Mathf.PI * 2);
        return new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * Random.Range(0f, floatRadius);
    }
}
