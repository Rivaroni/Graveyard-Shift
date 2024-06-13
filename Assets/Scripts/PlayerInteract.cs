using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerInteract : MonoBehaviour
{

    public float interactRange = 4f;

    void Update()
    {
        if(Input.GetKeyDown(KeyCode.E))
        {
            Collider[] colliderArray = Physics.OverlapSphere(transform.position, interactRange);
            foreach(Collider collider in colliderArray)
            {
                if (collider.TryGetComponent(out DoorController doorController))
                {
                    doorController.Interact();
                }

            }
        }
    }

    public DoorController GetInteractableObject()
    {
        List<DoorController> doorInteractableList = new List<DoorController>();
        Collider[] colliderArray = Physics.OverlapSphere(transform.position, interactRange);
        foreach (Collider collider in colliderArray)
        {
            if (collider.TryGetComponent(out DoorController doorController))
            {
                doorInteractableList.Add(doorController);
                return doorController;
            }

        }

        DoorController closestDoorInteractable = null;
        foreach (DoorController doorInteractable in doorInteractableList)
        {
            if(closestDoorInteractable == null)
            {
                closestDoorInteractable = doorInteractable;
            }
            else
            {
                if(Vector3.Distance(transform.position,doorInteractable.transform.position)
                    < Vector3.Distance(transform.position,closestDoorInteractable.transform.position))
                {
                    closestDoorInteractable = doorInteractable;
                }
            }
        }

        return null;
    }
}
