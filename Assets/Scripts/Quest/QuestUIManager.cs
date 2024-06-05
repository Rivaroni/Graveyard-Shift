using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class QuestUIManager : MonoBehaviour
{
    public List<QuestUIElement> questUIElements; // List of quest UI elements

    public void UpdateQuestUI(List<Quest> quests)
    {
        for (int i = 0; i < questUIElements.Count; i++)
        {
            if (i < quests.Count)
            {
                Quest quest = quests[i];
                QuestUIElement uiElement = questUIElements[i];

                uiElement.descriptionText.text = quest.Description;

                if (quest.TargetCount > 1)
                {
                    uiElement.progressText.text = quest.CurrentCount + "/" + quest.TargetCount;
                }
                else
                {
                    uiElement.progressText.gameObject.SetActive(false);
                }

                if (quest.IsCompleted)
                {
                    uiElement.checkmark.SetActive(true);
                }
                else
                {
                    uiElement.checkmark.SetActive(false);
                }

                uiElement.gameObject.SetActive(true);
            }
            else
            {
                questUIElements[i].gameObject.SetActive(false);
            }
        }
    }
}
