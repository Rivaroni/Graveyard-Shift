using UnityEngine;
using DG.Tweening;
using EvolveGames;

public class PlayerHide : MonoBehaviour
{
    private CharacterController characterController;
    private MovementEffects movementEffects;
    public bool IsHidden { get; private set; } = false;
    private Vector3 originalPosition;

    [SerializeField] private float movementDuration = 1.0f; // Duration for player movement

    void Start()
    {
        characterController = GetComponent<CharacterController>();
        movementEffects = GetComponentInChildren<MovementEffects>(); // Assuming MovementEffects is on a child object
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
            if (movementEffects != null) movementEffects.SetMovementFX(false); // Disable MovementEffects
            transform.DOMove(originalPosition, movementDuration).OnStart(() =>
            {
                characterController.enabled = false; // Disable during the movement
            }).OnComplete(() =>
            {
                characterController.enabled = true;
                IsHidden = false;
                if (movementEffects != null) movementEffects.SetMovementFX(true); // Enable MovementEffects
            });
        }
        else
        {
            // Hide with smooth movement
            originalPosition = transform.position; // Store the original position
            if (movementEffects != null) movementEffects.SetMovementFX(false); // Disable MovementEffects
            transform.DOMove(targetPosition, movementDuration).OnComplete(() =>
            {
                IsHidden = true;
                characterController.enabled = false; // Disable after reaching the hiding spot
            });
        }
    }
}
