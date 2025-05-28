using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SpawnObject : MonoBehaviour
{
    public List<GameObject> objPrefabs; // List of prefabs to choose from
    public Vector3 center;
    public Vector3 size;
    public LayerMask groundLayer; // Layer mask to identify ground
    public LayerMask obstacleLayer; // Layer mask to identify obstacles
    public float spawnRadius = 0.5f; // Radius to check for overlapping objects
    public float raycastHeightOffset = 10f; // Height offset to start the raycast from above
    public int maxAttempts = 10; // Maximum number of attempts to find a valid spawn position
    public float minDistanceBetweenSpawns = 2.0f; // Minimum distance between spawn positions
    public float spawnYOffset = 0.5f; // Offset to ensure the object spawns above the ground
    public Vector3 spawnRotation = Vector3.zero; // Default rotation for spawned objects
    public bool randomizeYRotation = false; // Boolean to toggle random Y rotation
    public bool uniqueSpawns = false; // Boolean to toggle unique spawns
    public bool forceSpawnAfterMaxAttempts = false; // Boolean to force spawn at random position after max attempts

    private List<Vector3> spawnedPositions = new List<Vector3>(); // Store positions of spawned objects
    private List<Vector3> attemptedPositions = new List<Vector3>(); // Store positions to visualize overlap checks
    private HashSet<int> usedPrefabIndices = new HashSet<int>(); // Store used prefab indices for unique spawns

    public GameObject SpawnObjectInArea()
    {
        if (objPrefabs == null || objPrefabs.Count == 0)
        {
            Debug.LogError("No prefabs set in objPrefabs list.");
            return null;
        }

        attemptedPositions.Clear(); // Clear the list for each spawn attempt

        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            Vector3 pos = center + new Vector3(Random.Range(-size.x / 2, size.x / 2), 0, Random.Range(-size.z / 2, size.z / 2));
            Vector3 raycastStartPos = pos + Vector3.up * raycastHeightOffset; // Start the raycast from above

            Debug.DrawRay(raycastStartPos, Vector3.down * (raycastHeightOffset + size.y), Color.blue, 2f); // Visualize the raycast

            if (Physics.Raycast(raycastStartPos, Vector3.down, out RaycastHit hit, raycastHeightOffset + size.y, groundLayer))
            {
                Vector3 spawnPos = hit.point + Vector3.up * spawnYOffset; // Add offset to spawn position
                attemptedPositions.Add(spawnPos); // Add the attempted position for visualization

                if (!IsOverlap(spawnPos) && IsFarEnoughFromOtherSpawns(spawnPos))
                {
                    spawnedPositions.Add(spawnPos);

                    // Use the configured rotation, randomize Y rotation if required
                    Quaternion rotation;
                    if (randomizeYRotation)
                    {
                        rotation = Quaternion.Euler(spawnRotation.x, Random.Range(0, 360), spawnRotation.z);
                    }
                    else
                    {
                        rotation = Quaternion.Euler(spawnRotation);
                    }

                    GameObject prefab = GetRandomPrefab();
                    if (prefab != null)
                    {
                        return Instantiate(prefab, spawnPos, rotation);
                    }
                }
            }
        }

        // If we reach here, all attempts failed. Check if we should force spawn.
        if (forceSpawnAfterMaxAttempts)
        {
            return ForceSpawnAtRandomPosition();
        }

//        Debug.LogWarning($"Failed to find a valid spawn position after {maxAttempts} attempts for {gameObject.name}.");
        return null;
    }

    private GameObject ForceSpawnAtRandomPosition()
    {
        // Generate a random position within the spawn area
        Vector3 randomPos = center + new Vector3(Random.Range(-size.x / 2, size.x / 2), 0, Random.Range(-size.z / 2, size.z / 2));
        Vector3 raycastStartPos = randomPos + Vector3.up * raycastHeightOffset;

        Vector3 spawnPos;
        
        // Try to find ground with raycast, if it fails just use a position at center height
        if (Physics.Raycast(raycastStartPos, Vector3.down, out RaycastHit hit, raycastHeightOffset + size.y, groundLayer))
        {
            spawnPos = hit.point + Vector3.up * spawnYOffset;
        }
        else
        {
            // If no ground found, spawn at the center Y position with the random X and Z
            spawnPos = new Vector3(randomPos.x, center.y + spawnYOffset, randomPos.z);
        }

        spawnedPositions.Add(spawnPos);

        // Use the configured rotation, randomize Y rotation if required
        Quaternion rotation;
        if (randomizeYRotation)
        {
            rotation = Quaternion.Euler(spawnRotation.x, Random.Range(0, 360), spawnRotation.z);
        }
        else
        {
            rotation = Quaternion.Euler(spawnRotation);
        }

        GameObject prefab = GetRandomPrefab();
        if (prefab != null)
        {
            Debug.LogWarning($"Force spawned object at position {spawnPos} after {maxAttempts} failed attempts for {gameObject.name}.");
            return Instantiate(prefab, spawnPos, rotation);
        }

        return null;
    }

    private GameObject GetRandomPrefab()
    {
        if (objPrefabs == null || objPrefabs.Count == 0)
        {
            Debug.LogError("No prefabs set in objPrefabs list.");
            return null;
        }

        int index;
        if (uniqueSpawns)
        {
            if (usedPrefabIndices.Count >= objPrefabs.Count)
            {
                Debug.LogWarning("All unique prefabs have been used.");
                return null;
            }

            do
            {
                index = Random.Range(0, objPrefabs.Count);
            } while (usedPrefabIndices.Contains(index));

            usedPrefabIndices.Add(index);
        }
        else
        {
            index = Random.Range(0, objPrefabs.Count);
        }

        return objPrefabs[index];
    }

    private bool IsOverlap(Vector3 position)
    {
        // Slightly increase the radius to ensure better overlap detection
        float adjustedSpawnRadius = spawnRadius * 1.1f;
        bool isOverlapping = Physics.CheckSphere(position, adjustedSpawnRadius, obstacleLayer);

        return isOverlapping;
    }

    private bool IsFarEnoughFromOtherSpawns(Vector3 position)
    {
        foreach (var spawnedPos in spawnedPositions)
        {
            if (Vector3.Distance(position, spawnedPos) < minDistanceBetweenSpawns)
            {
                return false;
            }
        }
        return true;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1, 0, 0, 0.5f);
        Gizmos.DrawCube(center, size);

        Gizmos.color = Color.red;
        foreach (var pos in attemptedPositions)
        {
            Gizmos.DrawSphere(pos, spawnRadius);
        }

        Gizmos.color = Color.green;
        foreach (var pos in spawnedPositions)
        {
            Gizmos.DrawSphere(pos, spawnRadius);
        }
    }
}