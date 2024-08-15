using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class WanderArea
{
    public Transform searchPoint; // The search point associated with this wander area
    public Collider wanderCollider; // The collider that defines the wander area
}

public class WanderAreaManager : MonoBehaviour
{
    public WanderArea[] wanderAreas; // Array of wander areas set up in the inspector
    public Transform player; // Reference to the player transform
    private WanderArea lastSelectedWanderArea; // To keep track of the last selected wander area

    // Method to get the closest wander area to the player
    public WanderArea GetClosestWanderArea()
    {
        if (wanderAreas.Length == 0) return null;

        WanderArea closestWanderArea = null;
        float closestDistance = Mathf.Infinity;

        foreach (WanderArea area in wanderAreas)
        {
            float distanceToPlayer = Vector3.Distance(player.position, area.searchPoint.position);
            if (area != lastSelectedWanderArea && distanceToPlayer < closestDistance)
            {
                closestDistance = distanceToPlayer;
                closestWanderArea = area;
            }
        }

        if (closestWanderArea != null)
        {
            lastSelectedWanderArea = closestWanderArea;
            Debug.Log($"Closest Wander Area: {closestWanderArea.wanderCollider.name}");
            return closestWanderArea;
        }
        else
        {
            // Fallback to random wander area
            Debug.LogWarning("Failed to find the closest wander area, picking a random one.");
            return GetRandomWanderArea();
        }
    }

    // Method to get a random wander area
    public WanderArea GetRandomWanderArea()
    {
        if (wanderAreas.Length == 0) return null;

        // Filter out the last selected wander area
        List<WanderArea> availableWanderAreas = new List<WanderArea>(wanderAreas);
        availableWanderAreas.Remove(lastSelectedWanderArea);

        int index = Random.Range(0, availableWanderAreas.Count);
        WanderArea selectedArea = availableWanderAreas[index];

        lastSelectedWanderArea = selectedArea;
        Debug.Log($"Randomly selected Wander Area: {selectedArea.wanderCollider.name}");
        return selectedArea;
    }
}
