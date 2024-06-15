using UnityEngine;
using DG.Tweening;

public class PlayerHide : MonoBehaviour
{
    private CharacterController characterController;
    private EvolveGames.PlayerController playerController;
    private bool isHidden = false;
    private Vector3 originalPosition;

    [SerializeField] private float movementDuration = 1.0f; // Duration for player movement

    void Start()
    {
        characterController = GetComponent<CharacterController>();
        playerController = GetComponent<EvolveGames.PlayerController>();
    }

    public void Hide(Vector3 hidePosition)
    {
        if (isHidden)
        {
            // Unhide with smooth movement
            transform.DOMove(originalPosition, movementDuration).OnStart(() =>
            {
                characterController.enabled = false; // Disable during the movement
                playerController.canWalk = false; // Disable player walking
            }).OnComplete(() =>
            {
                characterController.enabled = true;
                playerController.canWalk = true; // Re-enable player walking
                isHidden = false;
            });
        }
        else
        {
            // Hide with smooth movement
            originalPosition = transform.position; // Store the original position
            transform.DOMove(hidePosition, movementDuration).OnStart(() =>
            {
                characterController.enabled = false; // Disable during the movement
                playerController.canWalk = false; // Disable player walking
            }).OnComplete(() =>
            {
                isHidden = true;
                characterController.enabled = false; // Disable after reaching the hiding spot
                playerController.canWalk = false; // Ensure player walking remains disabled
            });
        }
    }
}
