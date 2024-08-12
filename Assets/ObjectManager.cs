using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ObjectManager : MonoBehaviour
{
    [System.Serializable]
    public class SpawnableObject
    {
        public GameObject prefab; // The prefab to spawn
        public float minSpeed = 1f; // Minimum speed for the object
        public float maxSpeed = 5f; // Maximum speed for the object
    }

    public List<SpawnableObject> objectsToSpawn; // List of objects to spawn
    public List<Transform> spawnPoints; // List of possible spawn points
    public Transform targetPoint; // The point that objects will move toward

    private List<GameObject> activeObjects = new List<GameObject>(); // List to keep track of active objects
    private Coroutine spawnCoroutine;
    private int lastSpawnPointIndex = -1; // To track the last used spawn point index

    void Start()
    {
        // Start spawning objects at random intervals
        if (spawnCoroutine == null)
        {
            spawnCoroutine = StartCoroutine(SpawnObjects());
        }
    }

    private IEnumerator SpawnObjects()
    {
        while (true)
        {
            // Select a random object from the list
            SpawnableObject selectedObject = objectsToSpawn[Random.Range(0, objectsToSpawn.Count)];

            // Select a random spawn point, making sure it's not the same as the last one used
            int spawnPointIndex;
            do
            {
                spawnPointIndex = Random.Range(0, spawnPoints.Count);
            }
            while (spawnPointIndex == lastSpawnPointIndex);

            lastSpawnPointIndex = spawnPointIndex;
            Transform selectedSpawnPoint = spawnPoints[spawnPointIndex];

            // Instantiate the object at the chosen spawn point
            GameObject newObject = Instantiate(selectedObject.prefab, selectedSpawnPoint.position, Quaternion.identity);
            activeObjects.Add(newObject);

            // Set a random speed for the object within the specified range
            float randomSpeed = Random.Range(selectedObject.minSpeed, selectedObject.maxSpeed);
            newObject.GetComponent<MoveObject>().Initialize(randomSpeed, targetPoint, true);

            // Wait for a random amount of time before spawning the next object
            float spawnInterval = Random.Range(1f, 4f); // Adjust these values as needed
            //Debug.Log($"Next spawn in {spawnInterval} seconds");
            yield return new WaitForSeconds(spawnInterval);
        }
    }
}
