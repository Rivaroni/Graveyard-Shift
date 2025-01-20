using System;
using UnityEngine;

[System.Serializable]
public class Quest
{
    public string Description;
    [TextArea]
    public string QuestUIDescription;
    public bool IsCompleted;
    
    // Tells whether this quest is currently “revealed”/active in the game flow
    public bool IsActive;  
    
    public int CurrentCount;
    public int TargetCount;

    public Quest(string description, int targetCount = 1)
    {
        Description = description;
        IsCompleted = false;
        IsActive = false;
        CurrentCount = 0;
        TargetCount = targetCount;
    }

    public void CheckCompletionStatus()
    {
        if (CurrentCount >= TargetCount)
        {
            IsCompleted = true;
        }
        else
        {
            IsCompleted = false;
        }
    }

    public void IncrementCount()
    {
        if (CurrentCount < TargetCount)
        {
            CurrentCount++;
            CheckCompletionStatus();
        }
    }

    public void DecrementCount()
    {
        if (CurrentCount > 0)
        {
            CurrentCount--;
            CheckCompletionStatus();
        }
    }
}
