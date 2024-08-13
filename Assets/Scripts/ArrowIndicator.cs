using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class ArrowIndicator : MonoBehaviour
{
    public float animationHeight = 0.5f; // Height of the up-and-down animation
    public float animationDuration = 1.0f; // Duration of the up-and-down animation
    public Transform cameraTransform; // Reference to the player's camera
    public CanvasGroup canvasGroup; // Reference to the CanvasGroup for controlling alpha

    private float initialAlpha;

    void Start()
    {
        if (canvasGroup == null)
        {
            canvasGroup = GetComponent<CanvasGroup>();
        }

        // Capture the initial alpha value and set it to 0
        initialAlpha = canvasGroup.alpha;
        canvasGroup.alpha = 0;

        // Start the fade-in animation
        FadeIn();

        // Start the up-and-down animation
        StartAnimation();
    }

    void Update()
    {
        // Make the arrow only rotate on the Y-axis to face the camera
        Vector3 direction = cameraTransform.position - transform.position;
        direction.y = 0; // Keep only the horizontal direction
        transform.rotation = Quaternion.LookRotation(direction);
    }

    void StartAnimation()
    {
        // Start the up-and-down animation using DoTween
        transform.DOMoveY(transform.position.y + animationHeight, animationDuration)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo); // Loop indefinitely, up and down
    }

    void FadeIn()
    {
        canvasGroup.DOFade(initialAlpha, 1.0f).SetEase(Ease.InOutSine);
    }

    public void FadeOut(float duration)
    {
        canvasGroup.DOFade(0, duration).SetEase(Ease.InOutSine);
    }
}
