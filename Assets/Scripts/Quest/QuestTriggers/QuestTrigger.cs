using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class QuestTrigger : MonoBehaviour
{
    public QuestManager questManager;
    public string questDescription = null;
    public string questTag = null;
    private HashSet<GameObject> trashInTrigger = new HashSet<GameObject>();

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(questTag))
        {
            Rigidbody rb = other.GetComponent<Rigidbody>();
            // Ensure the object is not being held
            if (rb != null && !rb.isKinematic)
            {
                GameObject obj = other.gameObject;
                if (!trashInTrigger.Contains(obj))
                {
                    trashInTrigger.Add(obj);
                    questManager.IncrementQuestCount(questDescription);
                    Debug.Log($"Quest Incremented: {questDescription} by {obj.name}");
                }
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag(questTag))
        {
            GameObject obj = other.gameObject;
            if (trashInTrigger.Contains(obj))
            {
                trashInTrigger.Remove(obj);
                questManager.DecrementQuestCount(questDescription);
            }
        }
    }
}
