using System;
using UnityEngine;

[System.Serializable]
public class QuestSpawnPair
{
    public string questID;         // The Quest's ID or description (e.g. "Mop", "Trash")
    public GameObject questObject; // The parent GameObject or prefab to activate
}
