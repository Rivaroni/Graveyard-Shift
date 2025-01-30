using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Spawnable
{
    public GameObject prefab;
    public float spawnWeight; // higher = more common
}


public class Spawner : MonoBehaviour
{
    [SerializeField] private List<Spawnable> spawnables;
    [SerializeField] private float spawnInterval = 1.0f; 
    [SerializeField] private Vector3 spawnPositionOffset; 
    private float nextSpawnTime;

    void Update()
    {
        if (Time.time > nextSpawnTime)
        {
            SpawnRandomPrefab();
            nextSpawnTime = Time.time + spawnInterval;
        }
    }

    void SpawnRandomPrefab()
    {
        float totalWeight = 0f;
        foreach (var s in spawnables) 
            totalWeight += s.spawnWeight;

        float randomValue = Random.Range(0, totalWeight);
        foreach (var s in spawnables)
        {
            if (randomValue < s.spawnWeight)
            {
                // Spawn this prefab
                Vector3 spawnPos = transform.position + spawnPositionOffset;
                Instantiate(s.prefab, spawnPos, Quaternion.identity);
                return;
            }
            randomValue -= s.spawnWeight;
        }
    }
}
