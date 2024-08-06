using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EndQuestManager : MonoBehaviour
{
    public GameObject endTrigger;
    public GameObject escapedTrigger;

    public DoorController door1; // Reference to the first door
    public DoorController door2; // Reference to the second door

    public GameObject lockNChains;

    private TaskInteraction endTaskInteraction;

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
            // Subscribe to the interaction start event
            endTaskInteraction.OnInteractionStart += CloseSpecifiedDoors;
        }
    }

    public void EndQuestTriggers()
    {
        endTrigger.SetActive(true);

        if (endTaskInteraction != null)
        {
            endTaskInteraction.InitializeTask();
        }
    }

    private void OnEndTaskComplete()
    {
        // Activate the escapedTrigger after the "End" task is completed
        escapedTrigger.SetActive(true);
        Debug.Log("End task completed. Escaped trigger activated.");

        // Close the specified doors
        CloseSpecifiedDoors();
        lockNChains.SetActive(true);

        // Start coroutine to disable DoorController components after a delay
        StartCoroutine(DisableDoorControllersAfterDelay(0.3f));
    }

    private void CloseSpecifiedDoors()
    {
        if (door1 != null)
        {
            door1.CloseDoor();
        }
        if (door2 != null)
        {
            door2.CloseDoor();
        }
    }

    private IEnumerator DisableDoorControllersAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (door1 != null)
        {
            door1.enabled = false;
        }
        if (door2 != null)
        {
            door2.enabled = false;
        }
    }
}
