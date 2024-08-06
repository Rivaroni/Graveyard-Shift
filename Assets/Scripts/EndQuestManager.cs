using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EndQuestManager : MonoBehaviour
{
    public GameObject endTrigger;
    public GameObject escapedTrigger;

    private TaskInteraction endTaskInteraction;
    private Canvas endTriggerCanvas;

    void Start()
    {
        endTrigger.SetActive(false);
        escapedTrigger.SetActive(false);

        // Get the TaskInteraction component from the endTrigger
        endTaskInteraction = endTrigger.GetComponent<TaskInteraction>();
        if (endTaskInteraction != null)
        {
            // Set the onComplete action for the task interaction
            endTaskInteraction.SetOnCompleteAction(OnEndTaskComplete);
        }

        // Get the Canvas component from the endTrigger
        endTriggerCanvas = endTrigger.GetComponentInChildren<Canvas>();
        if (endTriggerCanvas != null)
        {
            endTriggerCanvas.gameObject.SetActive(false);
        }
    }

    public void EndQuestTriggers()
    {
        endTrigger.SetActive(true);

        if (endTriggerCanvas != null)
        {
            endTriggerCanvas.gameObject.SetActive(true);
        }

        if (endTaskInteraction != null)
        {
            endTaskInteraction.InitializeTask();
        }
    }

    private void OnEndTaskComplete()
    {
        // Deactivate the endTrigger canvas
        if (endTriggerCanvas != null)
        {
            endTriggerCanvas.gameObject.SetActive(false);
        }

        // Activate the escapedTrigger after the "End" task is completed
        escapedTrigger.SetActive(true);
        Debug.Log("End task completed. Escaped trigger activated.");
    }
}
