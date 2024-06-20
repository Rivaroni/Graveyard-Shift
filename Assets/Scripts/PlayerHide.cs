using UnityEngine;
using DG.Tweening;

public class PlayerHide : MonoBehaviour
{
    private CharacterController characterController;
    public bool IsHidden { get; private set; } = false;
    private Vector3 originalPosition;

    [SerializeField] private float movementDuration = 1.0f; // Duration for player movement

    void Start()
    {
        characterController = GetComponent<CharacterController>();
    }

    private void Update()
    {
        // Debug.Log(IsHidden);
    }

    public void Hide(Vector3 targetPosition)
    {
        if (IsHidden)
        {
            // Unhide with smooth movement
            transform.DOMove(originalPosition, movementDuration).OnStart(() =>
            {
                characterController.enabled = false; // Disable during the movement
            }).OnComplete(() =>
            {
                characterController.enabled = true;
                IsHidden = false;
            });
        }
        else
        {
            // Hide with smooth movement
            originalPosition = transform.position; // Store the original position
            transform.DOMove(targetPosition, movementDuration).OnComplete(() =>
            {
                IsHidden = true;
                characterController.enabled = false; // Disable after reaching the hiding spot
            });
        }
    }
}
