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
    private Dictionary<string, Tween> activeTweens; // Dictionary to store active tweens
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

        activeTweens = new Dictionary<string, Tween>();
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
                if (activeTweens.ContainsKey(questId))
                {
                    activeTweens[questId].Kill(); // Kill the active tween if it exists
                }

                questHelper.SetActive(true);
                CanvasGroup canvasGroup = questHelper.GetComponent<CanvasGroup>();
                canvasGroup.alpha = 0;
                Tween tween = canvasGroup.DOFade(1, 0.5f).SetEase(Ease.InOutQuad); // Smooth fade-in animation

                activeTweens[questId] = tween;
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
                if (activeTweens.ContainsKey(questId))
                {
                    activeTweens[questId].Kill(); // Kill the active tween if it exists
                }

                CanvasGroup canvasGroup = questHelper.GetComponent<CanvasGroup>();
                Tween tween = canvasGroup.DOFade(0, 0.5f).SetEase(Ease.InOutQuad).OnComplete(() => questHelper.SetActive(false)); // Smooth fade-out animation

                activeTweens[questId] = tween;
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
                if (activeTweens.ContainsKey(questId))
                {
                    activeTweens[questId].Kill(); // Kill the active tween if it exists
                }

                CanvasGroup canvasGroup = questHelper.GetComponent<CanvasGroup>();
                Tween tween = canvasGroup.DOFade(0, 0.5f).SetEase(Ease.InOutQuad).OnComplete(() => questHelper.SetActive(false)); // Smooth fade-out animation

                activeTweens[questId] = tween;
                completedQuests.Add(questId);
            }
        }
    }
}
