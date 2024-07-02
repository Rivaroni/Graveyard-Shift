using UnityEngine;
using DG.Tweening;

public class HideController : MonoBehaviour
{
    [SerializeField] private string openText = "Hide";
    [SerializeField] private string closeText = "Exit";
    [SerializeField] private float secondsToClose = 2.0f; // Time in seconds before the door closes automatically
    [SerializeField] private float rotationDuration = 1.0f; // Duration for door rotation
    [SerializeField] private float movementDuration = 1.0f; // Duration for player movement

    public GameObject door;
    public Transform hidePosition; // Add this field to specify the hide position
    public Transform exitSpot; // Add this field to specify the exit position
    public float openRot = 90f, closeRot = 0f;
    public bool opening;
    public Camera playerCamera;
    public float maxInteractAngle = 45f; // Maximum angle to allow interaction

    private Collider playerCollider;
    private EvolveGames.PlayerController playerController; // Reference to the player controller to check sprinting state
    private float originalRotationX;
    private float originalRotationY;

    private void Start()
    {
        playerCollider = GameObject.FindWithTag("Player").GetComponent<Collider>();
        playerController = playerCollider.GetComponent<EvolveGames.PlayerController>(); // Assuming the PlayerController script is attached to the player

        // Store the initial X and Y rotation values
        originalRotationX = door.transform.localEulerAngles.x;
        originalRotationY = door.transform.localEulerAngles.y;
    }

    public void Interact()
    {
        PlayerHide playerHide = playerCollider.GetComponent<PlayerHide>();
        if (playerHide != null)
        {
            if (opening)
            {
                // Unhide logic
                AudioManager.Instance.PlaySFX("sfx_pmovehide", 0.05f);
                Sequence unhideSequence = DOTween.Sequence();
                unhideSequence.Append(door.transform.DOLocalRotate(new Vector3(originalRotationX, originalRotationY, openRot), rotationDuration))
                              .AppendCallback(() => playerHide.Hide(exitSpot.position)) // Move to exitSpot on unhide
                              .AppendInterval(movementDuration) // Using movementDuration for player movement
                              .Append(door.transform.DOLocalRotate(new Vector3(originalRotationX, originalRotationY, closeRot), rotationDuration))
                              .OnComplete(() => opening = false);
            }
            else
            {
                // Hide logic
                AudioManager.Instance.PlaySFX("sfx_pmovehide", 0.05f);
                Sequence hideSequence = DOTween.Sequence();
                hideSequence.Append(door.transform.DOLocalRotate(new Vector3(originalRotationX, originalRotationY, openRot), rotationDuration))
                            .AppendCallback(() => playerHide.Hide(hidePosition.position)) // Move to hidePosition on hide
                            .AppendInterval(secondsToClose)
                            .Append(door.transform.DOLocalRotate(new Vector3(originalRotationX, originalRotationY, closeRot), rotationDuration))
                            .OnComplete(() => opening = true);
            }
        }
    }

    public string GetInteractText()
    {
        return opening ? closeText : openText;
    }
}
