using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TrashManager : MonoBehaviour
{
    public SpawnObject spawnObject;
    public int numberOfTrashBags = 3;

    private List<GameObject> trashBags = new List<GameObject>();

    void Start()
    {
        SpawnTrashBags();
    }

    void SpawnTrashBags()
    {
        for (int i = 0; i < numberOfTrashBags; i++)
        {
            GameObject trash = spawnObject.SpawnObjectInArea();
            if (trash != null)
            {
                trashBags.Add(trash);
            }
        }
    }
}
