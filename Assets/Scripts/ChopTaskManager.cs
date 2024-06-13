using UnityEngine;

public class ChopTaskManager : MonoBehaviour
{
    public GameObject chopObject; // The single object to chop

    void Start()
    {
        AssignTask();
    }

    void AssignTask()
    {
        TaskInteraction taskInteraction = chopObject.GetComponent<TaskInteraction>();

        if (taskInteraction != null)
        {
            taskInteraction.SetOnCompleteAction(() =>
            {
                Debug.Log($"{taskInteraction.gameObject.name} chop task completed!");
            });

            taskInteraction.InitializeTask();
        }
    }
}
