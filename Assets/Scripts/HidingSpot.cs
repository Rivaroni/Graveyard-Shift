using UnityEngine;

public class HidingSpot : MonoBehaviour
{
    public Transform hidePosition;
    public Transform exitPosition;
    public bool useExitSpot = true; // Toggle to use exit spot or player's original position
    public string hideText = "Hide";
    public string exitText = "Exit";

    private bool isHidden = false;
    private Collider playerCollider;
    private PlayerHide playerHide;
    private Vector3 originalPosition; // To store player's original position if not using exit spot

    private void Start()
    {
        // Initialize playerCollider
        playerCollider = GameObject.FindWithTag("Player")?.GetComponent<Collider>();
        if (playerCollider == null)
        {
            Debug.LogError("Player collider not found. Please ensure there is a GameObject with the 'Player' tag and a Collider component in the scene.");
            return; // Exit Start method if the playerCollider is not found
        }

        // Initialize playerHide
        playerHide = playerCollider.GetComponent<PlayerHide>();
        if (playerHide == null)
        {
            Debug.LogError("PlayerHide component not found on the Player object. Please ensure the Player object has a PlayerHide component attached.");
            return; // Exit Start method if the PlayerHide component is not found
        }

        isHidden = false;

        // Additional checks for hide and exit positions
        if (hidePosition == null)
        {
            Debug.LogWarning("Hide position is not assigned. Please assign a hide position in the inspector.");
        }
        if (useExitSpot && exitPosition == null)
        {
            Debug.LogWarning("Exit position is not assigned, but useExitSpot is enabled. Please assign an exit position in the inspector or disable useExitSpot.");
        }
    }

    public void Interact()
    {
        if (isHidden)
        {
            // Unhide logic
            if (useExitSpot && exitPosition != null)
            {
                playerHide.Hide(exitPosition.position);
            }
            else
            {
                playerHide.Hide(originalPosition);
            }
            isHidden = false;
            AudioManager.Instance.PlaySFX("sfx_pmovehide", 0.1f);
        }
        else
        {
            // Hide logic
            originalPosition = playerCollider.transform.position; // Store the original position
            playerHide.Hide(hidePosition.position);
            isHidden = true;

            AudioManager.Instance.PlaySFX("sfx_pmovehide", 0.1f);
        }
    }

    public string GetInteractText()
    {
        return isHidden ? exitText : hideText;
    }

    private void OnDrawGizmos()
    {
        if (hidePosition != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawSphere(hidePosition.position, 0.2f);
        }
        if (exitPosition != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawSphere(exitPosition.position, 0.2f);
        }
    }
}
