using System.Collections.Generic;
using UnityEngine;

public class QuestManager : MonoBehaviour
{
    public List<Quest> quests = new List<Quest>();
    public QuestUIManager questUIManager; // Reference to the QuestUIManager
    public EndQuestManager endQuestManager; // Reference to the EndQuestManager
    public QuestHelperManager questHelperManager; // Reference to the QuestHelperManager
    private float audioVolume = 0.5f;

    public bool allQuestsCompletedButEnd = false; // Flag to indicate if all quests except "End" are completed

    private void Start()
    {
        UpdateQuestList();
    }

    private void Update()
    {
        //if (Input.GetKeyDown(KeyCode.P))
        //{
            //CompleteAllQuestsDebug();
        //}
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

                if (AllQuestsCompletedExcept("End", "Light"))
                {
                    allQuestsCompletedButEnd = true;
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

            // Hide the quest helper arrow if the quest count is 1 or above
            if (quest.CurrentCount >= 1 && !string.IsNullOrEmpty(quest.Description))
            {
                questHelperManager.HideQuestHelper(quest.Description);
            }

            if (!wasCompleted && quest.IsCompleted)
            {
                AudioManager.Instance.PlaySFX("sfx_goalcomplete", audioVolume);

                if (AllQuestsCompletedExcept("End", "Light"))
                {
                    allQuestsCompletedButEnd = true;
                    EndGame();
                }
            }
            else if (!quest.IsCompleted)
            {
                float pitch = CalculatePitch(quest.CurrentCount, quest.TargetCount);
                AudioManager.Instance.PlaySFXPitch("sfx_incgoal", 0.4f, pitch);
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
            AudioManager.Instance.PlaySFX("sfx_decgoal", 0.2f);
            UpdateQuestList();
        }
    }

    public int GetQuestCount(string description)
    {
        Quest quest = quests.Find(q => q.Description == description);
        if (quest != null)
        {
            return quest.CurrentCount;
        }
        return 0;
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
        //AudioManager.Instance.PlaySFX("sfx_questscomplete", 0.7f);

        if (endQuestManager != null)
        {
            endQuestManager.EndQuestTriggers();
        }
    }

    private void CompleteAllQuestsDebug()
    {
        foreach (Quest quest in quests)
        {
            if (quest.Description != "End" && quest.Description != "Light")
            {
                quest.CurrentCount = quest.TargetCount;
                quest.CheckCompletionStatus();
            }
        }
        UpdateQuestList();

        if (AllQuestsCompletedExcept("End", "Light"))
        {
            allQuestsCompletedButEnd = true;
            EndGame();
        }
    }

    private bool AllQuestsCompletedExcept(params string[] exceptions)
    {
        foreach (Quest quest in quests)
        {
            if (!quest.IsCompleted && !System.Array.Exists(exceptions, desc => desc == quest.Description))
            {
                return false;
            }
        }
        return true;
    }
}
