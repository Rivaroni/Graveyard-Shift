using UnityEngine;
using DG.Tweening;
using TMPro;
using UnityEngine.UI;

public class PlayerInteractUI : MonoBehaviour
{
    [SerializeField] private GameObject containerGameObject;
    [SerializeField] private PlayerInteract playerInteract;
    [SerializeField] private TextMeshProUGUI interactText;
    [SerializeField] private Image interactImage; // Image component to change the sprite
    [SerializeField] private Sprite eSprite; // Sprite for E interactions
    [SerializeField] private Sprite hSprite; // Sprite for H interactions
    private CanvasGroup canvasGroup;
    private Vector3 originalScale;
    private Vector3 expandedScale;

    private void Awake()
    {
        // Set the capacity for DOTween
        DOTween.SetTweensCapacity(500, 50);
    }

    private void Start()
    {
        canvasGroup = containerGameObject.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = containerGameObject.AddComponent<CanvasGroup>();
        }

        originalScale = containerGameObject.transform.localScale;
        expandedScale = originalScale * 1.1f; // Slightly larger scale for the pop effect
        containerGameObject.transform.localScale = Vector3.zero; // Start from zero scale
        containerGameObject.SetActive(false);
    }

    private void Update()
    {
        var interactableObject = playerInteract.GetInteractableObject();
        if (interactableObject != null)
        {
            Show(interactableObject);
        }
        else
        {
            Hide();
        }
    }

    private void Show(MonoBehaviour interactableObject)
    {
        if (!containerGameObject.activeSelf)
        {
            containerGameObject.SetActive(true);
            containerGameObject.transform.localScale = Vector3.zero; // Ensure starting scale is zero
            canvasGroup.blocksRaycasts = true;

            // Kill existing tweens on these objects to avoid conflicts
            containerGameObject.transform.DOKill();
            canvasGroup.DOKill();

            Sequence showSequence = DOTween.Sequence();
            showSequence.Append(containerGameObject.transform.DOScale(expandedScale, 0.2f).SetEase(Ease.OutBack))
                        .Append(containerGameObject.transform.DOScale(originalScale, 0.2f).SetEase(Ease.OutBack))
                        .Join(canvasGroup.DOFade(1, 0.2f)); // Fade in

            if (interactableObject is DoorController doorController)
            {
                interactText.text = doorController.GetInteractText();
                interactImage.sprite = eSprite; // Set to E sprite
            }
            else if (interactableObject is HideController hideController)
            {
                interactText.text = hideController.GetInteractText();
                interactImage.sprite = hSprite; // Set to H sprite
            }
            else if (interactableObject is HidingSpot hidingSpot)
            {
                interactText.text = hidingSpot.GetInteractText();
                interactImage.sprite = hSprite; // Set to H sprite
            }
        }
        else
        {
            // Update the interact text if the container is already visible
            if (interactableObject is DoorController doorController)
            {
                interactText.text = doorController.GetInteractText();
                interactImage.sprite = eSprite; // Set to E sprite
            }
            else if (interactableObject is HideController hideController)
            {
                interactText.text = hideController.GetInteractText();
                interactImage.sprite = hSprite; // Set to H sprite
            }
            else if (interactableObject is HidingSpot hidingSpot)
            {
                interactText.text = hidingSpot.GetInteractText();
                interactImage.sprite = hSprite; // Set to H sprite
            }
        }
    }

    private void Hide()
    {
        if (containerGameObject.activeSelf)
        {
            canvasGroup.blocksRaycasts = false;

            // Kill existing tweens on these objects to avoid conflicts
            containerGameObject.transform.DOKill();
            canvasGroup.DOKill();

            Sequence hideSequence = DOTween.Sequence();
            hideSequence.Append(containerGameObject.transform.DOScale(expandedScale, 0.2f).SetEase(Ease.OutBack))
                        .Append(containerGameObject.transform.DOScale(Vector3.zero, 0.2f).SetEase(Ease.OutBack))
                        .Join(canvasGroup.DOFade(0, 0.2f))
                        .OnComplete(() =>
                        {
                            containerGameObject.SetActive(false);
                        });
        }
    }
}
