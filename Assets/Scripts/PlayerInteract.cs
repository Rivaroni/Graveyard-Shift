using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerInteract : MonoBehaviour
{
    public float interactRange = 4f;
    public float interactionCooldown = 1f; // Cooldown duration in seconds for H key
    private bool canInteract = true; // Flag to control H key interaction

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.H) && canInteract)
        {
            Collider[] colliderArray = Physics.OverlapSphere(transform.position, interactRange);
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
                    doorController.Interact();
                }
                else if (collider.TryGetComponent(out PhoneManager phoneManager))
                {
                    phoneManager.Interact();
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
        Collider[] colliderArray = Physics.OverlapSphere(transform.position, interactRange);
        foreach (Collider collider in colliderArray)
        {
            if (collider.TryGetComponent(out DoorController doorController))
            {
                interactableList.Add(doorController);
            }
            if (collider.TryGetComponent(out HideController hideController))
            {
                interactableList.Add(hideController);
            }
            if (collider.TryGetComponent(out HidingSpot hidingSpot))
            {
                interactableList.Add(hidingSpot);
            }
            if (collider.TryGetComponent(out PhoneManager phoneManager))
            {
                interactableList.Add(phoneManager);
            }
        }

        MonoBehaviour closestInteractable = null;
        foreach (MonoBehaviour interactable in interactableList)
        {
            if (closestInteractable == null)
            {
                closestInteractable = interactable;
            }
            else
            {
                if (Vector3.Distance(transform.position, interactable.transform.position)
                    < Vector3.Distance(transform.position, closestInteractable.transform.position))
                {
                    closestInteractable = interactable;
                }
            }
        }

        return closestInteractable;
    }
}
