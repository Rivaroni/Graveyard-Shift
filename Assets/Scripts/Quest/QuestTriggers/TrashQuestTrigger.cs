using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TrashQuestTrigger : MonoBehaviour
{
    public QuestManager questManager;
    public string questDescription = "Trash";
    private HashSet<Collider> trashInTrigger = new HashSet<Collider>();

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Trash") && !trashInTrigger.Contains(other))
        {
            trashInTrigger.Add(other);
            questManager.IncrementQuestCount(questDescription);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Trash") && trashInTrigger.Contains(other))
        {
            trashInTrigger.Remove(other);
            questManager.DecrementQuestCount(questDescription);
        }
    }
}
