using UnityEngine;
using DG.Tweening;

public class PlayerHide : MonoBehaviour
{
    private CharacterController characterController;
    private bool isHidden = false;

    [SerializeField] private float movementDuration = 1.0f; // Duration for player movement

    void Start()
    {
        characterController = GetComponent<CharacterController>();
    }

    public void Hide(Vector3 hidePosition)
    {
        if (isHidden)
        {
            // Unhide with smooth movement
            transform.DOMove(hidePosition, movementDuration).OnStart(() =>
            {
                characterController.enabled = false; // Disable during the movement
            }).OnComplete(() =>
            {
                characterController.enabled = true;
                isHidden = false;
            });
        }
        else
        {
            // Hide with smooth movement
            transform.DOMove(hidePosition, movementDuration).OnComplete(() =>
            {
                isHidden = true;
                characterController.enabled = false; // Disable after reaching the hiding spot
            });
        }
    }
}
