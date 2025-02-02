using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerInteract : MonoBehaviour
{
    public float interactRange = 4f;
    public float hidingRange = 2f;
    public float interactionCooldown = 1f; // Cooldown duration in seconds for H key
    private bool canInteract = true; // Flag to control H key interaction

    void Update()
    {
        if (GameManager.gameover || PauseManager.GameIsPaused)
            return;

        if (Input.GetKeyDown(KeyCode.H) && canInteract)
        {
            Collider[] colliderArray = Physics.OverlapSphere(transform.position, hidingRange);
            foreach (Collider collider in colliderArray)
            {
                if (collider.TryGetComponent(out HideController hideController))
                {
                    hideController.Interact();
                    StartCoroutine(InteractionCooldown());
                    break;
                }
                if (collider.TryGetComponent(out HidingSpot hidingSpot))
                {
                    hidingSpot.Interact();
                    StartCoroutine(InteractionCooldown());
                    break;
                }
            }
        }

        if (Input.GetKeyDown(KeyCode.E))
        {
            Collider[] colliderArray = Physics.OverlapSphere(transform.position, interactRange);
            foreach (Collider collider in colliderArray)
            {
                if (collider.TryGetComponent(out DoorController doorController))
                {
                    if (doorController.enabled) // Ensure the DoorController is enabled
                    {
                        doorController.Interact();
                    }
                }
                else if (collider.TryGetComponent(out PhoneManager phoneManager))
                {
                    phoneManager.Interact();
                }
                else if (collider.TryGetComponent(out EscapeManager escapeManager))
                {
                    escapeManager.Interact(); // Ensure this method exists in EscapeManager
                }
            }
        }
    }

    private IEnumerator InteractionCooldown()
    {
        canInteract = false;
        yield return new WaitForSeconds(interactionCooldown);
        canInteract = true;
    }

   public MonoBehaviour GetInteractableObject()
{
    List<MonoBehaviour> interactableList = new List<MonoBehaviour>();

    // First, get general interactable objects (doors, phones, escape, etc.) using interactRange.
    Collider[] generalColliders = Physics.OverlapSphere(transform.position, interactRange);
    foreach (Collider collider in generalColliders)
    {
        if (collider.TryGetComponent(out DoorController doorController))
        {
            if (doorController.enabled) // Ensure the DoorController is enabled.
            {
                interactableList.Add(doorController);
            }
        }
        else if (collider.TryGetComponent(out PhoneManager phoneManager))
        {
            interactableList.Add(phoneManager);
        }
        else if (collider.TryGetComponent(out EscapeManager escapeManager))
        {
            interactableList.Add(escapeManager);
        }
    }

    // Next, get hiding-related objects using hidingRange.
    Collider[] hidingColliders = Physics.OverlapSphere(transform.position, hidingRange);
    foreach (Collider collider in hidingColliders)
    {
        if (collider.TryGetComponent(out HideController hideController))
        {
            interactableList.Add(hideController);
        }
        else if (collider.TryGetComponent(out HidingSpot hidingSpot))
        {
            interactableList.Add(hidingSpot);
        }
    }

    // Now, choose the closest interactable object from the combined list.
    MonoBehaviour closestInteractable = null;
    float closestDistance = float.MaxValue;
    foreach (MonoBehaviour interactable in interactableList)
    {
        float distance = Vector3.Distance(transform.position, interactable.transform.position);
        if (distance < closestDistance)
        {
            closestDistance = distance;
            closestInteractable = interactable;
        }
    }

    return closestInteractable;
}

}
