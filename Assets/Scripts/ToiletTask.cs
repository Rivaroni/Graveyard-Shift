using UnityEngine;

public class ToiletTask : TaskInteraction
{
    void Start()
    {
        InitializeTask();
        SetOnCompleteAction(UnclogToilet);
        Debug.Log("ToiletTask Start - Initializing Task");
    }

    void UnclogToilet()
    {
        Debug.Log("Toilet unclogged!");
    }
}
