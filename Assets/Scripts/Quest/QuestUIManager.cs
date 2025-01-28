using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class QuestUIManager : MonoBehaviour
{
    [Tooltip("Each line on the notepad, in top-to-bottom order.")]
    public List<QuestUIElement> questUIElements;

    private int nextLineIndex = 0; // The next free line for newly activated quests

    private void Start()
    {
        // Hide all lines at the start (set alpha to 0)
        foreach (var line in questUIElements)
        {
            var canvasGroup = line.GetComponent<CanvasGroup>();
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0; // Invisible
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }

            if(line.questImages != null)
            {
                line.questImages.SetActive(false);
            }
        }
    }

    /// <summary>
    /// Called whenever the QuestManager "activates" a quest (e.g., intro or new wave).
    /// This places the quest on the next free line and smoothly reveals it.
    /// </summary>
    public void AssignQuestToNextLine(Quest quest)
    {
//        Debug.Log($"AssignQuestToNextLine called for quest '{quest.Description}' on line index {nextLineIndex}");

        // Ensure we have a free line for this quest
        if (nextLineIndex >= questUIElements.Count)
        {
            Debug.LogWarning("No more lines in the QuestUI! Can't display quest: " + quest.Description);
            return;
        }

        QuestUIElement line = questUIElements[nextLineIndex];
        nextLineIndex++;  // Reserve this line

        // Attach the quest so we know which one we’re displaying
        line.assignedQuest = quest;

        // Set the quest name/description
        line.descriptionText.text = quest.QuestUIDescription;

        if(line.assignedQuest.Description == "Safe")
        {
            if(line.questImages != null)
            {
                line.questImages.SetActive(true);
            }
        }

        // Show initial progress
        if (quest.TargetCount > 1)
        {
            line.progressText.text = quest.CurrentCount + "/" + quest.TargetCount;
            line.progressText.gameObject.SetActive(true);
        }
        else
        {
            line.progressText.gameObject.SetActive(false);
        }

        // Hide checkmark if not completed
        line.checkmark.SetActive(false);

        // Fade in the line using a coroutine
        var canvasGroup = line.GetComponent<CanvasGroup>();
        if (canvasGroup != null)
        {
            StartCoroutine(FadeInCanvasGroup(canvasGroup, 0.5f)); // Fade in over 0.5 seconds
        }
    }

    /// <summary>
    /// Call this any time a quest's progress or completion changes,
    /// so the lines reflect correct progress text and checkmark.
    /// </summary>
    public void UpdateQuestUI()
    {
        // We only update lines that have already been assigned (0..nextLineIndex-1)
        for (int i = 0; i < nextLineIndex; i++)
        {
            QuestUIElement line = questUIElements[i];
            Quest quest = line.assignedQuest;
            if (quest == null) continue;

            // If completed, show checkmark & hide progress
            if (quest.IsCompleted)
            {
                line.checkmark.SetActive(true);
                line.progressText.gameObject.SetActive(false);
            }
            else
            {
                // Still in progress
                line.checkmark.SetActive(false);

                // If quest has more than 1 required count, display progress "X/Y"
                if (quest.TargetCount > 1)
                {
                    line.progressText.text = quest.CurrentCount + "/" + quest.TargetCount;
                    line.progressText.gameObject.SetActive(true);
                }
                else
                {
                    line.progressText.gameObject.SetActive(false);
                }
            }
        }
    }

    /// <summary>
    /// Coroutine to fade in a CanvasGroup.
    /// </summary>
    private IEnumerator FadeInCanvasGroup(CanvasGroup canvasGroup, float duration)
    {
        float startAlpha = canvasGroup.alpha;
        float timeElapsed = 0;

        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;

        while (timeElapsed < duration)
        {
            timeElapsed += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(startAlpha, 1, timeElapsed / duration);
            yield return null;
        }

        canvasGroup.alpha = 1; // Ensure it's fully visible
    }
}
