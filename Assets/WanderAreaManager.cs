using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class WanderArea
{
    public Transform searchPoint; // The search point associated with this wander area
    public Collider wanderCollider; // The collider that defines the wander area
}

public class WanderAreaManager : MonoBehaviour
{
    public WanderArea[] wanderAreas; // Array of wander areas set up in the inspector

    // Provide a method to get a random wander area
    public WanderArea GetRandomWanderArea()
    {
        if (wanderAreas.Length == 0) return null;
        int index = Random.Range(0, wanderAreas.Length);
        return wanderAreas[index];
    }
}
