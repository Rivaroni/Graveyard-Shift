using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TrashQuestTrigger : MonoBehaviour
{
    public QuestManager questManager;
    public string questDescription = "Trash"; 

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Trash"))
        {
            questManager.IncrementQuestCount(questDescription);
        }
    }
}
