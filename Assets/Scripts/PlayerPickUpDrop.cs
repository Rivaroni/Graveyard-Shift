using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerPickUpDrop : MonoBehaviour
{
    [SerializeField] private Transform playerCameraTransform;
    [SerializeField] private LayerMask pickUpLayerMask;
    [SerializeField] private Transform objectGrabPointTransform;
    [SerializeField] private CrosshairAnimator crosshairAnimator; // Reference to the CrosshairAnimator component
    [SerializeField] private QuestHelperManager questHelperManager; // Reference to the QuestHelperManager
    [SerializeField] private QuestManager questManager; // Reference to the QuestManager

    private ObjectGrabbable objectGrabbable;

    private void Update()
    {
        if (GameManager.gameover)
            return;

        if (Input.GetKeyDown(KeyCode.F))
        {
            if (objectGrabbable == null)
            {
                // Not carrying an object, try to grab
                float pickUpDistance = 3f;
                if (Physics.Raycast(playerCameraTransform.position,
                    playerCameraTransform.forward,
                    out RaycastHit raycastHit, pickUpDistance))
                {
                    if (raycastHit.transform.TryGetComponent(out objectGrabbable))
                    {
                        objectGrabbable.Grab(objectGrabPointTransform);
                        crosshairAnimator.OnObjectGrabbed(); // Call the OnObjectGrabbed method

                        // Show the quest helper arrow if the object has a quest ID and quest count is less than 1
                        if (!string.IsNullOrEmpty(objectGrabbable.questId) && questManager.GetQuestCount(objectGrabbable.questId) < 1)
                        {
                            questHelperManager.ShowQuestHelper(objectGrabbable.questId);
                        }
                    }
                }
            }
            else
            {
                // Currently carrying something, drop
                objectGrabbable.Drop();

                // Hide the quest helper arrow if the object has a quest ID
                if (!string.IsNullOrEmpty(objectGrabbable.questId))
                {
                    questHelperManager.HideQuestHelper(objectGrabbable.questId);
                }

                objectGrabbable = null;
                crosshairAnimator.OnObjectReleased(); // Call the OnObjectReleased method
            }
        }
    }
}
