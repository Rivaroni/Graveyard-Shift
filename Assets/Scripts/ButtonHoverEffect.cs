using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using DG.Tweening;

public class ButtonHoverEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public float scaleFactor = 1.2f; // Factor to enlarge the button by
    public float duration = 0.2f; // Duration of the scaling animation
    private Vector3 normalScale; // Original scale of the button

    private void Start()
    {
        normalScale = transform.localScale; // Store the original scale
    }

    // When the mouse pointer enters the button area
    public void OnPointerEnter(PointerEventData eventData)
    {
        transform.DOScale(normalScale * scaleFactor, duration).SetEase(Ease.OutQuad).SetUpdate(true); // Smoothly enlarge the button using real-time
    }

    // When the mouse pointer exits the button area
    public void OnPointerExit(PointerEventData eventData)
    {
        transform.DOScale(normalScale, duration).SetEase(Ease.OutQuad).SetUpdate(true); // Smoothly reset to the original scale using real-time
    }
}
