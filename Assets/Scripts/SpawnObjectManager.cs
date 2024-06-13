using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SpawnObjectManager : MonoBehaviour
{
    public SpawnObject spawnObject;
    public int numOfObjects = 2;

    private List<GameObject> objects = new List<GameObject>();

    void Start()
    {
        SpawnObj();
    }

    void SpawnObj()
    {
        for (int i = 0; i < numOfObjects; i++)
        {
            GameObject obj = spawnObject.SpawnObjectInArea();
            if (obj != null)
            {
                objects.Add(obj);
            }
        }
    }
}
