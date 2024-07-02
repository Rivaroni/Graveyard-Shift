using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class CrosshairAnimator : MonoBehaviour
{
    public Image crosshairImage;
    public float targetAlpha = 0.5f;
    public float normalAlpha = 1f;
    public float animationDuration = 0.5f;
    public float scaleFactor = 1.2f; // Multiplier for the scale
    public Transform playerCameraTransform; // Reference to the player's camera

    private Color originalColor;
    private Vector3 originalScale;
    private bool isAnimating;
    private bool isObjectGrabbed;

    void Start()
    {
        // Store the original color and scale
        originalColor = crosshairImage.color;
        originalScale = crosshairImage.rectTransform.localScale;
    }

    void Update()
    {
        CheckForObjectGrabbable();
    }

    private void CheckForObjectGrabbable()
    {
        if (isObjectGrabbed) // If an object is grabbed, do not animate the crosshair
        {
            return;
        }

        float checkDistance = 3f;
        if (Physics.Raycast(playerCameraTransform.position, playerCameraTransform.forward, out RaycastHit hit, checkDistance))
        {
            // Check if the hit object or any of its children have the ObjectGrabbable component
            ObjectGrabbable grabbable = hit.transform.GetComponent<ObjectGrabbable>();
            if (grabbable == null)
            {
                grabbable = hit.transform.GetComponentInChildren<ObjectGrabbable>();
            }

            if (grabbable != null)
            {
                if (!isAnimating)
                {
                    AnimateCrosshair();
                    isAnimating = true;
                }
            }
            else
            {
                if (isAnimating)
                {
                    ResetCrosshair();
                    isAnimating = false;
                }
            }
        }
        else
        {
            if (isAnimating)
            {
                ResetCrosshair();
                isAnimating = false;
            }
        }
    }

    public void AnimateCrosshair()
    {
        // Animate the crosshair alpha to targetAlpha
        crosshairImage.DOFade(targetAlpha, animationDuration);

        // Animate the crosshair scale to larger than the original
        Vector3 targetScale = originalScale * scaleFactor;
        crosshairImage.rectTransform.DOScale(targetScale, animationDuration).OnComplete(() =>
        {
            // Shrink back to slightly larger than the original scale
            crosshairImage.rectTransform.DOScale(originalScale * 1.1f, animationDuration / 2).OnComplete(() =>
            {
                // Return to the original scale
                crosshairImage.rectTransform.DOScale(originalScale, animationDuration / 2);
            });
        });
    }

    public void ResetCrosshair()
    {
        // Reset the crosshair alpha to normalAlpha
        crosshairImage.DOFade(normalAlpha, animationDuration);

        // Reset the crosshair scale to the original scale smoothly
        crosshairImage.rectTransform.DOScale(originalScale, animationDuration);
    }

    public void OnObjectGrabbed()
    {
        isObjectGrabbed = true;
        ResetCrosshair();
    }

    public void OnObjectReleased()
    {
        isObjectGrabbed = false;
    }
}
