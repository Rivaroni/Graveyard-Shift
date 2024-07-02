using System.Collections.Generic;
using UnityEngine;

public class QuestManager : MonoBehaviour
{
    public List<Quest> quests = new List<Quest>();
    public QuestUIManager questUIManager; // Reference to the QuestUIManager
    private float audioVolume = 0.3f;

    private void Start()
    {
        UpdateQuestList();
    }

    public void CompleteQuest(string description)
    {
        Quest quest = quests.Find(q => q.Description == description);
        if (quest != null)
        {
            bool wasCompleted = quest.IsCompleted;
            quest.CheckCompletionStatus();

            if (!wasCompleted && quest.IsCompleted)
            {
                AudioManager.Instance.PlaySFX("sfx_goalcomplete", audioVolume);
                UpdateQuestList();

                if (quests.TrueForAll(q => q.IsCompleted))
                {
                    EndGame();
                }
            }
            else
            {
                UpdateQuestList();
            }
        }
    }

    public void IncrementQuestCount(string description)
    {
        Quest quest = quests.Find(q => q.Description == description);
        if (quest != null)
        {
            bool wasCompleted = quest.IsCompleted;
            quest.IncrementCount();

            if (!wasCompleted && quest.IsCompleted)
            {
                AudioManager.Instance.PlaySFX("sfx_goalcomplete", audioVolume);

                if (quests.TrueForAll(q => q.IsCompleted))
                {
                    EndGame();
                }
            }
            else if (!quest.IsCompleted)
            {
                float pitch = CalculatePitch(quest.CurrentCount, quest.TargetCount);
                AudioManager.Instance.PlaySFXPitch("sfx_incgoal", 0.1f, pitch);
            }

            UpdateQuestList();
        }
    }

    public void DecrementQuestCount(string description)
    {
        Quest quest = quests.Find(q => q.Description == description);
        if (quest != null)
        {
            quest.DecrementCount();
            AudioManager.Instance.PlaySFX("sfx_decgoal", 0.05f);
            UpdateQuestList();
        }
    }

    private float CalculatePitch(int currentCount, int targetCount)
    {
        float progress = (float)currentCount / targetCount;
        return Mathf.Lerp(1.0f, 2.0f, progress); // Adjust the pitch range as needed
    }

    private void UpdateQuestList()
    {
        if (questUIManager != null)
        {
            questUIManager.UpdateQuestUI(quests);
        }
    }

    private void EndGame()
    {
        Debug.Log("All quests completed! Game over.");
        AudioManager.Instance.PlaySFX("sfx_questscomplete", audioVolume);
    }
}