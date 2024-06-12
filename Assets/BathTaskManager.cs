using System.Collections.Generic;
using UnityEngine;

public class BathTaskManager : MonoBehaviour
{
    public List<GameObject> bathroomObjects; // List of all bathroom objects
    public int numberOfTasks = 4; // Number of tasks to assign

    private List<GameObject> selectedObjects = new List<GameObject>(); // List to store selected objects

    void Start()
    {
        AssignRandomTasks();
        DeactivateUnselectedObjects();
    }

    void AssignRandomTasks()
    {
        List<GameObject> tempBathroomObjects = new List<GameObject>(bathroomObjects); // Create a temporary list

        for (int i = 0; i < numberOfTasks; i++)
        {
            if (tempBathroomObjects.Count == 0) break; // If no more objects left to select

            int randomIndex = Random.Range(0, tempBathroomObjects.Count);
            selectedObjects.Add(tempBathroomObjects[randomIndex]);
            tempBathroomObjects.RemoveAt(randomIndex); // Modify the temporary list
        }

        foreach (GameObject obj in selectedObjects)
        {
            TaskInteraction taskInteraction = obj.GetComponent<TaskInteraction>();

            if (taskInteraction != null)
            {
                Debug.Log("Assigning task to " + obj.name);
                AssignTaskToObject(taskInteraction);
            }
        }
    }

    void AssignTaskToObject(TaskInteraction taskInteraction)
    {
        taskInteraction.SetOnCompleteAction(() =>
        {
            Debug.Log($"{taskInteraction.gameObject.name} task completed!");
        });

        taskInteraction.InitializeTask();
    }

    void DeactivateUnselectedObjects()
    {
        foreach (GameObject obj in bathroomObjects)
        {
            if (!selectedObjects.Contains(obj))
            {
                TaskInteraction taskInteraction = obj.GetComponent<TaskInteraction>();
                if (taskInteraction != null)
                {
                    taskInteraction.enabled = false;
                }

                // Deactivate all Canvas components in children
                Canvas[] canvases = obj.GetComponentsInChildren<Canvas>(true);
                foreach (Canvas canvas in canvases)
                {
                    canvas.gameObject.SetActive(false);
                }
            }
        }
    }
}
