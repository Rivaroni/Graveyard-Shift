using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class QuestHelperManager : MonoBehaviour
{
    public GameObject trashQuestHelper;
    public GameObject safeQuestHelper;
    public GameObject condimentQuestHelper;
    public GameObject garbageQuestHelper;

    private Dictionary<string, GameObject> questHelpers;
    private HashSet<string> completedQuests;
    private HashSet<string> shownQuests;

    void Start()
    {
        questHelpers = new Dictionary<string, GameObject>
        {
            { "Tables", trashQuestHelper },
            { "Safe", safeQuestHelper },
            { "Kitchen", condimentQuestHelper },
            { "Trash", garbageQuestHelper }
        };

        completedQuests = new HashSet<string>();
        shownQuests = new HashSet<string>();

        // Deactivate all quest helper arrows at the start
        foreach (var questHelper in questHelpers.Values)
        {
            if (questHelper != null)
            {
                questHelper.SetActive(false);
            }
        }
    }

    public void ShowQuestHelper(string questId)
    {
        if (!completedQuests.Contains(questId) && questHelpers.ContainsKey(questId) && !shownQuests.Contains(questId))
        {
            GameObject questHelper = questHelpers[questId];
            if (questHelper != null)
            {
                questHelper.SetActive(true);
                questHelper.GetComponent<CanvasGroup>().DOFade(1, 0.5f); // Fade in over 0.5 seconds
                shownQuests.Add(questId); // Track that the arrow has been shown
            }
        }
    }

    public void HideQuestHelper(string questId)
    {
        if (questHelpers.ContainsKey(questId))
        {
            GameObject questHelper = questHelpers[questId];
            if (questHelper != null)
            {
                questHelper.GetComponent<CanvasGroup>().DOFade(0, 0.5f).OnComplete(() => questHelper.SetActive(false)); // Fade out over 0.5 seconds
                shownQuests.Remove(questId);
            }
        }
    }

    public void CompleteQuest(string questId)
    {
        if (questHelpers.ContainsKey(questId))
        {
            GameObject questHelper = questHelpers[questId];
            if (questHelper != null)
            {
                questHelper.GetComponent<CanvasGroup>().DOFade(0, 0.5f).OnComplete(() => questHelper.SetActive(false)); // Fade out over 0.5 seconds
                completedQuests.Add(questId);
            }
        }
    }
}
