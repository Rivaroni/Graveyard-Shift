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

                        // Show the quest helper arrow if the grabbed object has a valid quest ID and the quest is not completed
                        if (!string.IsNullOrEmpty(objectGrabbable.questId) && !questManager.IsQuestCompleted(objectGrabbable.questId))
                        {
                            questHelperManager.ShowQuestHelper(objectGrabbable.questId);
                        }
                    }
                }
            }
            else
            {
                // Currently carrying something, drop
                string droppedQuestId = objectGrabbable.questId; // Store the questId before resetting
                objectGrabbable.Drop();
                objectGrabbable = null;
                crosshairAnimator.OnObjectReleased(); // Call the OnObjectReleased method

                // Hide the quest helper arrow for the dropped object
                if (!string.IsNullOrEmpty(droppedQuestId))
                {
                    questHelperManager.HideQuestHelper(droppedQuestId);
                }
            }
        }
    }


}
