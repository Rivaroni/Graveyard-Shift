using System.Collections.Generic;
using UnityEngine;

public class QuestUIManager : MonoBehaviour
{
    public List<QuestUIElement> questUIElements;

    public void UpdateQuestUI(List<Quest> quests)
    {
        for (int i = 0; i < questUIElements.Count; i++)
        {
            if (i < quests.Count)
            {
                Quest quest = quests[i];
                QuestUIElement uiElement = questUIElements[i];

                if (quest.IsCompleted)
                {
                    // If the quest is completed, hide the progress text and show the checkmark
                    uiElement.progressText.gameObject.SetActive(false);
                    uiElement.checkmark.SetActive(true);
                }
                else
                {
                    // If the quest is not completed, show the progress text and update it
                    if (quest.TargetCount > 1)
                    {
                        uiElement.progressText.text = quest.CurrentCount + "/" + quest.TargetCount;
                        uiElement.progressText.gameObject.SetActive(true);
                    }
                    else
                    {
                        uiElement.progressText.gameObject.SetActive(false);
                    }

                    uiElement.checkmark.SetActive(false);
                }

                // Activate the quest UI element
                uiElement.gameObject.SetActive(true);
            }
            else
            {
                // Deactivate the unused quest UI element
                questUIElements[i].gameObject.SetActive(false);
            }
        }
    }
}
