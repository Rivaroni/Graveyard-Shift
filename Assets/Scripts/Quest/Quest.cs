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

    public void CompleteQuest()
    {
        IsCompleted = true;
    }

    public void IncrementCount()
    {
        if (!IsCompleted)
        {
            CurrentCount++;
            if (CurrentCount >= TargetCount)
            {
                CompleteQuest();
            }
        }
    }
}