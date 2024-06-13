using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SafeManager : MonoBehaviour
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

    // Optional: Method to respawn puddles if necessary
    public void RespawnPuddles()
    {
        foreach (GameObject puddle in objects)
        {
            if (puddle != null)
            {
                Destroy(puddle);
            }
        }
        objects.Clear();
        SpawnObj();
    }
}
