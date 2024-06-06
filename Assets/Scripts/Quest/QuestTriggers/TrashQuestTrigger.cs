using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TrashQuestTrigger : MonoBehaviour
{
    public QuestManager questManager;
    public string questDescription = null;
    public string questTag = null;
    private HashSet<Collider> trashInTrigger = new HashSet<Collider>();

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(questTag) && !trashInTrigger.Contains(other))
        {
            trashInTrigger.Add(other);
            questManager.IncrementQuestCount(questDescription);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag(questTag) && trashInTrigger.Contains(other))
        {
            trashInTrigger.Remove(other);
            questManager.DecrementQuestCount(questDescription);
        }
    }
}
