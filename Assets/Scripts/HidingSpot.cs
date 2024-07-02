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
        playerCollider = GameObject.FindWithTag("Player").GetComponent<Collider>();
        playerHide = playerCollider.GetComponent<PlayerHide>();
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
            AudioManager.Instance.PlaySFX("sfx_pmovehide", 0.05f);
        }
        else
        {
            // Hide logic
            originalPosition = playerCollider.transform.position; // Store the original position
            playerHide.Hide(hidePosition.position);
            isHidden = true;

            AudioManager.Instance.PlaySFX("sfx_pmovehide", 0.05f);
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
