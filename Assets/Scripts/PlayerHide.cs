using UnityEngine;
using EvolveGames;
using System.Collections;

public class PlayerHide : MonoBehaviour
{
    private CharacterController characterController;
    private MovementEffects movementEffects;
    public bool IsHidden { get; private set; } = false;
    public HeadBob headBob;
    private Vector3 originalPosition;
    private ItemChange itemChange;

    [SerializeField] private float movementDuration = 1.0f;

    void Start()
    {
        characterController = GetComponent<CharacterController>();
        movementEffects = GetComponentInChildren<MovementEffects>();
        itemChange = GetComponent<ItemChange>();

        movementEffects.SetMovementFX(true);
        characterController.enabled = true;
        IsHidden = false;
    }

    private void Update()
    {
        if (GameManager.gameover)
        {
            StopAllCoroutines();
            IsHidden = false;
            Hide(transform.position);
        }
    }

    public void Hide(Vector3 targetPosition)
    {
        if (this == null || characterController == null || transform == null)
        {
            Debug.LogWarning("One or more components are missing. Aborting Hide.");
            return;
        }

        StopAllCoroutines(); // Stop any ongoing hide or unhide movement

        if (IsHidden)
        {
            IsHidden = false;
            if (movementEffects != null) movementEffects.SetMovementFX(false);
            StartCoroutine(MoveToPosition(originalPosition, () =>
            {
                characterController.enabled = true;
                headBob.enabled = true;
                
                if (movementEffects != null) movementEffects.SetMovementFX(true);
                itemChange.Hide(false); // Call to change item visibility
            }));
        }
        else
        {
            IsHidden = true;
            originalPosition = transform.position;
            if (movementEffects != null) movementEffects.SetMovementFX(false);
            StartCoroutine(MoveToPosition(targetPosition, () =>
            {
                
                characterController.enabled = false;
                headBob.enabled = false;
            }));
        }
    }

    private IEnumerator MoveToPosition(Vector3 targetPosition, System.Action onComplete)
    {
        float elapsedTime = 0f;
        Vector3 startingPosition = transform.position;

        while (elapsedTime < movementDuration)
        {
            transform.position = Vector3.Lerp(startingPosition, targetPosition, elapsedTime / movementDuration);
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        transform.position = targetPosition;
        onComplete?.Invoke();
    }
}
