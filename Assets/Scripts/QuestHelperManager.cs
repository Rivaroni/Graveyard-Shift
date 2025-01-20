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
    private Dictionary<string, Tween> activeTweens; 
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

    /// <summary>
    /// Show arrow if quest hasn't been completed, hasn't been shown yet, and has a valid dictionary key.
    /// </summary>
    public void ShowQuestHelperIfNeeded(Quest quest)
    {
        // Example logic: if CurrentCount == 0, we show the arrow to guide the player
        if (!quest.IsCompleted && quest.CurrentCount < 1)
        {
            ShowQuestHelper(quest.Description);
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
                    activeTweens[questId].Kill();
                }

                questHelper.SetActive(true);
                CanvasGroup canvasGroup = questHelper.GetComponent<CanvasGroup>();
                canvasGroup.alpha = 0;
                Tween tween = canvasGroup.DOFade(1, 0.5f).SetEase(Ease.InOutQuad);

                activeTweens[questId] = tween;
                shownQuests.Add(questId);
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
                    activeTweens[questId].Kill();
                }

                CanvasGroup canvasGroup = questHelper.GetComponent<CanvasGroup>();
                Tween tween = canvasGroup.DOFade(0, 0.5f)
                    .SetEase(Ease.InOutQuad)
                    .OnComplete(() => questHelper.SetActive(false));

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
                    activeTweens[questId].Kill();
                }

                CanvasGroup canvasGroup = questHelper.GetComponent<CanvasGroup>();
                Tween tween = canvasGroup.DOFade(0, 0.5f)
                    .SetEase(Ease.InOutQuad)
                    .OnComplete(() => questHelper.SetActive(false));

                activeTweens[questId] = tween;
                completedQuests.Add(questId);
            }
        }
    }
}
