using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SpawnObjectManager : MonoBehaviour
{
    [Header("General Spawn Settings")]
    [Tooltip("Reference to the primary SpawnObject script used for general area spawning.")]
    public SpawnObject spawnObject;          // Reference to your primary SpawnObject script
    [Tooltip("Number of objects to spawn.")]
    public int numOfObjects = 2;            // Number of objects to spawn

    [Header("Predefined Spawn Points Settings")]
    [Tooltip("Toggle to use predefined SpawnObject instances instead of general area spawning.")]
    public bool usePredefinedSpawnObjects = false; // Toggle for using predefined SpawnObjects

    [Tooltip("List of SpawnObject instances for spawning objects.")]
    public List<SpawnObject> spawnObjects = new List<SpawnObject>(); // List of SpawnObject instances

    [Tooltip("Maximum attempts to spawn an object using different SpawnObjects.")]
    public int maxSpawnAttempts = 5;        // Maximum attempts to spawn using different SpawnObjects

    private List<GameObject> objects = new List<GameObject>(); // List to keep track of spawned objects

    void Start()
    {
        SpawnObj();
    }

    /// <summary>
    /// Spawns objects based on the configured settings.
    /// </summary>
    void SpawnObj()
    {
        for (int i = 0; i < numOfObjects; i++)
        {
            GameObject obj = null;

            if (usePredefinedSpawnObjects && spawnObjects.Count > 0)
            {
                obj = SpawnAtRandomSpawnObject();
            }
            else
            {
                // Fallback to general area spawning
                obj = spawnObject.SpawnObjectInArea();
            }

            if (obj != null)
            {
                objects.Add(obj);
            }
            else
            {
                Debug.LogWarning($"Failed to spawn object #{i + 1}");
            }
        }
    }

    /// <summary>
    /// Attempts to spawn an object using a random SpawnObject from the list.
    /// If spawning fails, it retries with different SpawnObjects up to maxSpawnAttempts.
    /// </summary>
    /// <returns>The spawned GameObject if successful; otherwise, null.</returns>
    GameObject SpawnAtRandomSpawnObject()
    {
        List<int> triedIndices = new List<int>();
        int attempts = 0;

        while (attempts < maxSpawnAttempts && triedIndices.Count < spawnObjects.Count)
        {
            int randomIndex = Random.Range(0, spawnObjects.Count);

            // Ensure we don't try the same SpawnObject again
            if (triedIndices.Contains(randomIndex))
            {
                attempts++;
                continue;
            }

            SpawnObject selectedSpawnObject = spawnObjects[randomIndex];
            triedIndices.Add(randomIndex);
            attempts++;

            // Attempt to spawn using the selected SpawnObject's SpawnObjectInArea method
            GameObject obj = selectedSpawnObject.SpawnObjectInArea();

            if (obj != null)
            {
                return obj; // Successful spawn
            }

            // If spawn failed, log and try next SpawnObject
            Debug.LogWarning($"Spawn failed at {selectedSpawnObject.name}. Attempt {attempts} of {maxSpawnAttempts}.");
        }

        // All attempts failed
        Debug.LogError("All spawn attempts failed.");
        return null;
    }
}
