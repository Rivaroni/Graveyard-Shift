using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PuddleManager : MonoBehaviour
{
    public SpawnObject spawnObject;
    public int numberOfPuddles = 5;

    private List<GameObject> puddles = new List<GameObject>();

    void Start()
    {
        SpawnPuddles();
    }

    void SpawnPuddles()
    {
        for (int i = 0; i < numberOfPuddles; i++)
        {
            GameObject puddle = spawnObject.SpawnObjectInArea();
            if (puddle != null)
            {
                puddles.Add(puddle);
            }
        }
    }

    // Optional: Method to respawn puddles if necessary
    public void RespawnPuddles()
    {
        foreach (GameObject puddle in puddles)
        {
            if (puddle != null)
            {
                Destroy(puddle);
            }
        }
        puddles.Clear();
        SpawnPuddles();
    }
}
