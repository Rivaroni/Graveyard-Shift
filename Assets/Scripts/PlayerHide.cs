using UnityEngine;
using DG.Tweening;
using EvolveGames;

public class PlayerHide : MonoBehaviour
{
    private CharacterController characterController;
    private MovementEffects movementEffects;
    public bool IsHidden { get; private set; } = false;
    private Vector3 originalPosition;
    private ItemChange itemChange;

    [SerializeField] private float movementDuration = 1.0f;

    void Start()
    {
        characterController = GetComponent<CharacterController>();
        movementEffects = GetComponentInChildren<MovementEffects>();
        itemChange = GetComponent<ItemChange>();
    }

    private void Update()
    {
        // Debug.Log(IsHidden);
    }

    public void Hide(Vector3 targetPosition)
    {
        if (IsHidden)
        {
            if (movementEffects != null) movementEffects.SetMovementFX(false);
            transform.DOMove(originalPosition, movementDuration).OnStart(() =>
            {
                characterController.enabled = false;
            }).OnComplete(() =>
            {
                characterController.enabled = true;
                IsHidden = false;
                if (movementEffects != null) movementEffects.SetMovementFX(true);
                itemChange.Hide(false); // Call to change item visibility
            });
        }
        else
        {
            originalPosition = transform.position;
            if (movementEffects != null) movementEffects.SetMovementFX(false);
            transform.DOMove(targetPosition, movementDuration).OnComplete(() =>
            {
                IsHidden = true;
                characterController.enabled = false;
            });
        }
    }
}
