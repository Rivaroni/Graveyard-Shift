using UnityEngine;
using System.Collections.Generic;

public class QuestManager : MonoBehaviour
{
    [Header("Quest Setup")]
    public Quest introQuest;           // Always appears first
    public List<Quest> randomQuests;   // Pool to reveal in waves
    public Quest lightQuest;           // Special quest to restore power
    public Quest endQuest;             // Final quest (optional)

    public GameManager gameManager;

    [Header("Quest Spawners")]
    public List<QuestSpawnPair> questSpawners; 

    private Dictionary<string, GameObject> questSpawnerDict;

    [Header("References")]
    public QuestUIManager questUIManager;
    public EndQuestManager endQuestManager;
    public QuestHelperManager questHelperManager;

    [Header("Settings")]
    [SerializeField] private int questsPerWave = 2;
    [SerializeField] private float audioVolume = 0.5f;

    // Track which quests are currently active vs. waiting to be revealed
    private List<Quest> activeQuests = new List<Quest>();
    private List<Quest> remainingQuests = new List<Quest>();

    // Power management
    private bool isPowerOn = true;
    private bool hasOutageHappened = false; // If you only want one outage in the game

    // For AI difficulty scaling
    private int totalQuestCount;

    // If all quests except "End" are done, we might do a final check
    public bool allQuestsCompletedButEnd = false;
    public SlasherManager slasherManager;
    public ChocolateManager chocolateManager; 

        // Define a delegate and event for quest updates
    public delegate void QuestUpdated(string description, int currentCount);
    public event QuestUpdated OnQuestUpdated;

    public PlanktonJumpscare planktonJumpscare;

    private void DebugCompleteQuests()
    {
        Debug.Log("Debug: Completing all active quests...");

        foreach (var quest in activeQuests)
        {
            if (!quest.IsCompleted)
            {
                quest.CurrentCount = quest.TargetCount; // Set progress to complete
                quest.CheckCompletionStatus();         // Mark as completed
                Debug.Log($"Quest '{quest.Description}' completed.");
            }
        }

        // Handle quest completion logic for all active quests
        foreach (var quest in new List<Quest>(activeQuests)) // Create a copy since activeQuests may be modified
        {
            if (quest.IsCompleted)
            {
                HandleQuestCompletion(quest);
            }
        }

        // Update the UI after completing the quests
        UpdateQuestUI();
    }

    void Update()
    {
        // TODO: REMOVE THIS DEBUG CODE
        /*if (Input.GetKeyDown(KeyCode.P))
        {
            DebugCompleteQuests();
        }*/
    }

    //--------------------------------------------------------------------
    void Start()
    {
        questSpawnerDict = new Dictionary<string, GameObject>();
        foreach (var pair in questSpawners)
        {
            questSpawnerDict[pair.questID] = pair.questObject;
            // Make sure they start inactive so players can't complete the quest early
            if (pair.questObject != null)
            {
                pair.questObject.SetActive(false);
            }
        }

        // Separate the final two quests (Trash and Kitchen) from the random pool
        SeparateFinalQuests();

        // Count how many total quests for difficulty scaling
        totalQuestCount = 1 + randomQuests.Count; // intro + random (including final two)
        if (lightQuest != null) totalQuestCount++;
        if (endQuest != null)   totalQuestCount++;

        // Start with the intro
        ActivateIntroQuest();

        UpdateQuestUI();
    }

    private void SeparateFinalQuests()
    {
        // Populate the pool of random quests (keep all quests in the list)
        remainingQuests.AddRange(randomQuests);

        // Shuffle the remaining quests for randomization
        ShuffleQuests(remainingQuests);

        Debug.Log($"Total random quests: {remainingQuests.Count} quests");
        Debug.Log("Trash and Kitchen will be reserved for the final wave");
    }

    private void ShuffleQuests(List<Quest> questList)
    {
        for (int i = 0; i < questList.Count; i++)
        {
            Quest temp = questList[i];
            int randomIndex = Random.Range(i, questList.Count);
            questList[i] = questList[randomIndex];
            questList[randomIndex] = temp;
        }
    }

    private void SpawnItemsForQuest(Quest quest)
    {
        string questID = quest.Description;  // e.g. "Mop", "Trash", "Bath"
        if (questSpawnerDict.ContainsKey(questID))
        {
            GameObject questObj = questSpawnerDict[questID];
            if (questObj != null)
            {
                // Turn on the quest items
                questObj.SetActive(true);
            }
        }
    }

    //--------------------------------------------------------------------
    #region Wave Activation Logic

    private void ActivateIntroQuest()
    {
        introQuest.IsActive = true;
        introQuest.CurrentCount = 0;
        activeQuests.Add(introQuest);

        // Assign the intro quest to the top line of the to-do list
        questUIManager.AssignQuestToNextLine(introQuest);

        SpawnItemsForQuest(introQuest);
    }

    private void ActivateNextWave()
    {
        // Don't activate Trash and Kitchen during normal waves - they're reserved for post-power outage
        List<Quest> availableQuests = GetAvailableNonFinalQuests();
        
        if (availableQuests.Count == 0)
        {
            // No more regular quests available, check if we should do end quest
            if (endQuest != null && !endQuest.IsCompleted && !endQuest.IsActive)
            {
                ActivateEndQuest();
            }
            else
            {
                CheckIfGameShouldEnd();
            }
            return;
        }

        // Reveal X new quests from the available pool (excluding Trash and Kitchen)
        int questsToActivate = Mathf.Min(questsPerWave, availableQuests.Count);
        
        for (int i = 0; i < questsToActivate; i++)
        {
            // Find the first available non-final quest
            Quest chosen = null;
            for (int j = 0; j < remainingQuests.Count; j++)
            {
                Quest candidate = remainingQuests[j];
                if (IsTrashOrKitchen(candidate))
                {
                    // Always skip Trash and Kitchen during normal waves
                    continue;
                }
                
                chosen = candidate;
                remainingQuests.RemoveAt(j);
                break;
            }

            if (chosen == null) break;

            chosen.IsActive = true;
            chosen.CurrentCount = 0;
            activeQuests.Add(chosen);

            // Put this quest on the next available line
            questUIManager.AssignQuestToNextLine(chosen);

            SpawnItemsForQuest(chosen);

            ObjectiveManager.UpdateObjectiveText(ObjectiveManager.Instance.defaultObjText, true);
        }
    }

    private List<Quest> GetAvailableNonFinalQuests()
    {
        List<Quest> available = new List<Quest>();
        foreach (Quest quest in remainingQuests)
        {
            if (!IsTrashOrKitchen(quest))
            {
                available.Add(quest);
            }
        }
        return available;
    }

    private bool IsTrashOrKitchen(Quest quest)
    {
        return quest.Description == "Trash" || quest.Description == "Kitchen";
    }

    private void ActivateFinalTwoQuests()
    {
        Debug.Log("Activating final two quests: Trash and Kitchen");
        
        // Find and activate Trash and Kitchen quests from remaining quests
        List<Quest> finalQuests = new List<Quest>();
        for (int i = remainingQuests.Count - 1; i >= 0; i--)
        {
            if (IsTrashOrKitchen(remainingQuests[i]))
            {
                finalQuests.Add(remainingQuests[i]);
                remainingQuests.RemoveAt(i);
            }
        }

        foreach (Quest quest in finalQuests)
        {
            quest.IsActive = true;
            quest.CurrentCount = 0;
            activeQuests.Add(quest);

            // Put this quest on the next available line
            questUIManager.AssignQuestToNextLine(quest);

            SpawnItemsForQuest(quest);
        }

        ObjectiveManager.UpdateObjectiveText(ObjectiveManager.Instance.defaultObjText, true);
    }

    private void ActivateEndQuest()
    {
        if (endQuest == null) return;
        endQuest.IsActive = true;
        endQuest.CurrentCount = 0;
        activeQuests.Add(endQuest);

        slasherManager.SetPhase(SlasherPhase.EndGame);
        endQuestManager.EndQuestTriggers();
    }

    #endregion
    //--------------------------------------------------------------------
    #region Light/Power Logic

    // When the power goes out, the player must do "lightQuest" only
    public void TriggerPowerOutage()
    {
        if (lightQuest == null) return;

        gameManager.StartOrRestartControlLightsBeforePowerOutage();

        Debug.Log("Power is out! Only LightQuest is active now.");
        isPowerOn = false;

        // Deactivate everything but the lightQuest
        foreach (var q in activeQuests)
        {
            if (q != lightQuest)
                q.IsActive = false;
        }
        activeQuests.Clear();

        // Ensure Light quest is not completed + is active
        lightQuest.IsActive = true;
        lightQuest.CurrentCount = 0;
        activeQuests.Add(lightQuest);

        slasherManager.SetPhase(SlasherPhase.PowerOutage);

        //UpdateQuestUI();
    }

    private void RestorePower()
    {
        Debug.Log("Power is restored!");
        isPowerOn = true;

        // Remove the lightQuest from active
        activeQuests.Remove(lightQuest);

        // After power outage, always activate Kitchen and Trash quests
        ActivateFinalTwoQuests();
        
        UpdateQuestUI();
    }

    #endregion
    //--------------------------------------------------------------------
    #region Completion Logic

    public void CompleteQuest(string description)
    {
        Quest quest = activeQuests.Find(q => q.Description == description);
        if (quest == null) return;

        // If power is off, only the lightQuest can be progressed
        if (!isPowerOn && quest != lightQuest) return;

        bool wasCompleted = quest.IsCompleted;
        quest.CheckCompletionStatus();

        if (!wasCompleted && quest.IsCompleted)
        {
            AudioManager.Instance.PlaySFX("sfx_goalcomplete", audioVolume);
            questHelperManager.CompleteQuest(quest.Description);

            HandleQuestCompletion(quest);
        }
        UpdateQuestUI();
    }

    public void IncrementQuestCount(string description)
    {
        Quest quest = activeQuests.Find(q => q.Description == description);
        if (quest == null) return;
        if (!isPowerOn && quest != lightQuest) return; // block progress if power off

        bool wasCompleted = quest.IsCompleted;
        quest.IncrementCount();

        if (!wasCompleted && quest.IsCompleted)
        {
            AudioManager.Instance.PlaySFX("sfx_goalcomplete", audioVolume);
            questHelperManager.CompleteQuest(quest.Description);
            HandleQuestCompletion(quest);
        }
        else if (!quest.IsCompleted)
        {
            // Provide incremental feedback
            float pitch = CalculatePitch(quest.CurrentCount, quest.TargetCount);
            AudioManager.Instance.PlaySFXPitch("sfx_incgoal", 0.4f, pitch);
            Debug.Log($"Incrementing quest count for {description}. Current: {quest.CurrentCount}");

            // Possibly hide the arrow after the first increment
            if (quest.CurrentCount >= 1)
            {
                questHelperManager.HideQuestHelper(quest.Description);
            }
        }

        if (quest == lightQuest && quest.CurrentCount == 1)
        {
            Debug.Log("[QuestManager] Light quest count = 1. Moving Slasher to player's last position.");
            slasherManager.MoveSlasherToPlayerPositionAndLook();
            planktonJumpscare.TriggerJumpscare();

        }

                // Invoke the event after updating the quest
        OnQuestUpdated?.Invoke(quest.Description, quest.CurrentCount);

        UpdateQuestUI();
    }

    public int GetQuestCount(string description)
{
    // Check the Intro Quest
    if (introQuest != null && introQuest.Description == description)
    {
        return introQuest.CurrentCount;
    }

    // Check the Light Quest
    if (lightQuest != null && lightQuest.Description == description)
    {
        return lightQuest.CurrentCount;
    }

    // Check the End Quest
    if (endQuest != null && endQuest.Description == description)
    {
        return endQuest.CurrentCount;
    }

    // Check within the Random Quests
    foreach (var quest in randomQuests)
    {
        if (quest.Description == description)
        {
            return quest.CurrentCount;
        }
    }

    // If none found, return 0
    return 0;
}
    public void DecrementQuestCount(string description)
    {
        Quest quest = activeQuests.Find(q => q.Description == description);
        if (quest == null) return;
        if (!isPowerOn && quest != lightQuest) return; // block progress if power off

        quest.DecrementCount();
        AudioManager.Instance.PlaySFX("sfx_decgoal", 0.2f);
        Debug.Log("Decrementing quest count for " + description);

        UpdateQuestUI();
    }

    private void HandleQuestCompletion(Quest quest)
    {
        // If it was the lightQuest, restore power
        if (quest == lightQuest)
        {
            RestorePower();
            return;
        }

        if (quest == introQuest)
        {
            Debug.Log("Intro quest completed! Triggering dimming phase.");
            gameManager.StartOrRestartDimmingPhase();
            slasherManager.SetPhase(SlasherPhase.WindowEvent);
        }

        // If all active quests are finished
        if (AllActiveQuestsCompleted())
        {
            // Remove them from the active list
            activeQuests.RemoveAll(q => q.IsCompleted);

            // Decide WHEN to trigger the outage
            if (!hasOutageHappened && ShouldTriggerOutageNow())
            {
                hasOutageHappened = true;
                TriggerPowerOutage();
                return;
            }

            // Otherwise, normal wave flow
            if (remainingQuests.Count > 0)
            {
                // Check if we have non-final quests available
                List<Quest> availableQuests = GetAvailableNonFinalQuests();
                if (availableQuests.Count > 0)
                {
                    ActivateNextWave();
                }
                else
                {
                    // Only Trash and Kitchen left, but they should wait for power outage
                    if (endQuest != null && !endQuest.IsActive && !endQuest.IsCompleted)
                    {
                        ActivateEndQuest();
                    }
                    else
                    {
                        CheckIfGameShouldEnd();
                    }
                }
            }
            else
            {
                // Possibly do endQuest or finalize
                if (endQuest != null && !endQuest.IsActive && !endQuest.IsCompleted)
                {
                    ActivateEndQuest();
                }
                else
                {
                    CheckIfGameShouldEnd();
                }
            }
        }

        // Scale AI difficulty
        UpdateAIDifficulty();
    }

    public bool IsQuestCompleted(string questId)
    {
        Quest quest = FindQuestById(questId);
        return quest != null && quest.IsCompleted;
    }

    private Quest FindQuestById(string questId)
    {
        // Search for the quest in intro, random, light, or end quests
        if (introQuest.Description == questId) return introQuest;
        if (lightQuest != null && lightQuest.Description == questId) return lightQuest;
        if (endQuest != null && endQuest.Description == questId) return endQuest;

        foreach (Quest quest in randomQuests)
        {
            if (quest.Description == questId)
            {
                return quest;
            }
        }

        return null; // Quest not found
    }


    private bool AllActiveQuestsCompleted()
    {
        foreach (Quest q in activeQuests)
        {
            if (!q.IsCompleted) return false;
        }
        return true;
    }

    private bool ShouldTriggerOutageNow()
    {
        // Example: trigger outage around 30%-50% quest completion
        float progress = (float)GetTotalCompletedQuests() / (float)totalQuestCount;
        return (progress >= 0.5f && progress < 0.7f);
    }

    private void CheckIfGameShouldEnd()
    {
        if (AllQuestsCompletedExcept("End", "Light"))
        {
            allQuestsCompletedButEnd = true;
            EndGame();
        }
    }

    private bool AllQuestsCompletedExcept(params string[] exceptions)
    {
        // If introQuest not completed and not in exceptions => fail
        if (!introQuest.IsCompleted && !IsInExceptions(introQuest, exceptions)) return false;

        // If any random quest not completed and not in exceptions => fail
        foreach (Quest q in randomQuests)
        {
            if (!q.IsCompleted && !IsInExceptions(q, exceptions))
                return false;
        }

        // Skip endQuest or lightQuest if in exceptions, etc.
        return true;
    }

    private bool IsInExceptions(Quest quest, string[] exceptions)
    {
        foreach (string e in exceptions)
        {
            if (quest.Description == e) return true;
        }
        return false;
    }

    private void EndGame()
    {
        if (endQuestManager != null)
        {
            endQuestManager.EndQuestTriggers();
        }
    }

    #endregion
    //--------------------------------------------------------------------
    #region AI Difficulty Scaling

    private void UpdateAIDifficulty()
    {
        int completedCount = GetTotalCompletedQuests();
        float progress = (float)completedCount / (float)totalQuestCount;
        if (slasherManager != null)
        {
            slasherManager.AdjustDifficulty(progress);
        }
        else
        {
            Debug.LogWarning("SlasherManager reference is not set in QuestManager.");
        }
        Debug.Log($"AI difficulty updated: {progress * 100f}%");
    }

    private int GetTotalCompletedQuests()
    {
        int count = 0;
        if (introQuest.IsCompleted) count++;
        if (lightQuest != null && lightQuest.IsCompleted) count++;
        foreach (Quest q in randomQuests)
        {
            if (q.IsCompleted) count++;
        }
        if (endQuest != null && endQuest.IsCompleted) count++;
        return count;
    }

    #endregion
    //--------------------------------------------------------------------
    #region UI & Utility

    private float CalculatePitch(int currentCount, int targetCount)
    {
        float progress = (float)currentCount / targetCount;
        return Mathf.Lerp(1.0f, 2.0f, progress);
    }

    private void UpdateQuestUI()
    {
        // Show only active quests in the UI
        if (questUIManager != null)
        {
            questUIManager.UpdateQuestUI();
        }
    }

    #endregion
    //--------------------------------------------------------------------

}