using System.Collections.Generic;
using UnityEngine;

public class QuestManager : MonoBehaviour
{
    public List<Quest> quests = new List<Quest>();
    public QuestUIManager questUIManager; // Reference to the QuestUIManager

    private void Start()
    {
        UpdateQuestList();
    }

    public void CompleteQuest(string description)
    {
        Quest quest = quests.Find(q => q.Description == description);
        if (quest != null)
        {
            quest.CheckCompletionStatus();
            UpdateQuestList();
        }
    }

    public void IncrementQuestCount(string description)
    {
        Quest quest = quests.Find(q => q.Description == description);
        if (quest != null)
        {
            quest.IncrementCount();
            UpdateQuestList();
        }
    }

    public void DecrementQuestCount(string description)
    {
        Quest quest = quests.Find(q => q.Description == description);
        if (quest != null)
        {
            quest.DecrementCount();
            UpdateQuestList();
        }
    }

    private void UpdateQuestList()
    {
        if (questUIManager != null)
        {
            questUIManager.UpdateQuestUI(quests);
        }

        if (quests.TrueForAll(q => q.IsCompleted))
        {
            EndGame();
        }
    }

    private void EndGame()
    {
        Debug.Log("All quests completed! Game over.");
    }
}
