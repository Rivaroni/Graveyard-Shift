[System.Serializable]
public class Quest
{
    public string Description;
    public bool IsCompleted;
    public int CurrentCount;
    public int TargetCount;

    public Quest(string description, int targetCount = 1)
    {
        Description = description;
        IsCompleted = false;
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
