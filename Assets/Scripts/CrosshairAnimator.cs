using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class CrosshairAnimator : MonoBehaviour
{
    [Header("References")]
    public Image crosshairImage;
    public Transform playerCameraTransform; // Reference to the player's camera

    [Header("Crosshair Sprites")]
    public Sprite defaultSprite;
    public Sprite handSprite;

    [Header("Animation Settings")]
    public float targetAlpha = 0.5f;
    public float normalAlpha = 1f;
    public float animationDuration = 0.5f;
    public float scaleFactor = 1.2f; // Multiplier for the scale

    [Header("Base Scales")]
    public float defaultBaseScale = 1.0f;  // For the normal crosshair
    public float handBaseScale = 0.7f;     // Smaller scale for the hand sprite

    private Color originalColor;
    private Vector3 originalScale;
    private bool isAnimating;
    private bool isObjectGrabbed;

    private float currentBaseScale; // We'll switch this depending on which sprite is used

    void Start()
    {
        // Store the original color and scale
        originalColor = crosshairImage.color;
        originalScale = crosshairImage.rectTransform.localScale;

        // Initialize with the default sprite and default base scale
        crosshairImage.sprite = defaultSprite;
        currentBaseScale = defaultBaseScale;
    }

    void Update()
    {
        CheckForObjectGrabbable();
    }

    private void CheckForObjectGrabbable()
    {
        // If an object is already grabbed, ignore crosshair changes
        if (isObjectGrabbed) return;

        float checkDistance = 3f;
        if (Physics.Raycast(playerCameraTransform.position, playerCameraTransform.forward, out RaycastHit hit, checkDistance))
        {
            // Check if the hit object or any child has the ObjectGrabbable component
            ObjectGrabbable grabbable = hit.transform.GetComponent<ObjectGrabbable>();
            if (grabbable == null)
            {
                grabbable = hit.transform.GetComponentInChildren<ObjectGrabbable>();
            }

            if (grabbable != null)
            {
                // If we haven't started animating yet, switch to the hand sprite
                if (!isAnimating)
                {
                    crosshairImage.sprite = handSprite;
                    currentBaseScale = handBaseScale;  // Switch to smaller scale
                    AnimateCrosshair();
                    isAnimating = true;
                }
            }
            else
            {
                // Not grabbable: revert to default sprite if we are currently animating
                if (isAnimating)
                {
                    crosshairImage.sprite = defaultSprite;
                    currentBaseScale = defaultBaseScale; // Revert
                    ResetCrosshair();
                    isAnimating = false;
                }
            }
        }
        else
        {
            // Nothing hit: if we are animating, revert to default
            if (isAnimating)
            {
                crosshairImage.sprite = defaultSprite;
                currentBaseScale = defaultBaseScale;
                ResetCrosshair();
                isAnimating = false;
            }
        }
    }

    public void AnimateCrosshair()
    {
        // Fade the crosshair to targetAlpha
        crosshairImage.DOFade(targetAlpha, animationDuration);

        // Calculate a "base" scale depending on whether we're showing the default or hand sprite
        Vector3 baseScale = originalScale * currentBaseScale;
        Vector3 targetScale = baseScale * scaleFactor;

        // Tween to the larger scale, then shrink back down
        crosshairImage.rectTransform.DOScale(targetScale, animationDuration).OnComplete(() =>
        {
            // Shrink to slightly larger than base
            crosshairImage.rectTransform.DOScale(baseScale * 1.1f, animationDuration / 2).OnComplete(() =>
            {
                // Finally return to the base scale
                crosshairImage.rectTransform.DOScale(baseScale, animationDuration / 2);
            });
        });
    }

    public void ResetCrosshair()
    {
        // Fade the crosshair back to normalAlpha
        crosshairImage.DOFade(normalAlpha, animationDuration);

        // Return to whichever base scale we’re using
        Vector3 baseScale = originalScale * currentBaseScale;
        crosshairImage.rectTransform.DOScale(baseScale, animationDuration);
    }

    // Called externally when an object is grabbed
    public void OnObjectGrabbed()
    {
        isObjectGrabbed = true;
        // Switch back to the default sprite
        crosshairImage.sprite = defaultSprite;
        currentBaseScale = defaultBaseScale;
        ResetCrosshair();
    }

    // Called externally when an object is released
    public void OnObjectReleased()
    {
        isObjectGrabbed = false;
    }
}
