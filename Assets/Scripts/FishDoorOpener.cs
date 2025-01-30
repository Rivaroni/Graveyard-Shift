using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

public class FishDoorOpener : MonoBehaviour
{
    [Header("Raycast Settings")]
    public float raycastDistance = 2f; // Distance to detect doors
    public float raycastHeightOffset = 0.5f; // Height offset for raycast origin

    [Header("Interaction Settings")]
    public float doorInteractionCooldown = 2f; // Cooldown duration for door interactions

    private NavMeshAgent navAgent;
    private Dictionary<DoorController, float> doorInteractionTimes; // Track interaction times for each door

    void Start()
    {
        // Get the NavMeshAgent component attached to this GameObject
        navAgent = GetComponent<NavMeshAgent>();
        if (navAgent == null)
        {
            Debug.LogError("FishDoorOpener requires a NavMeshAgent component.");
        }

        doorInteractionTimes = new Dictionary<DoorController, float>();
    }

    void Update()
    {
        CheckForDoors();
        UpdateDoorInteractionTimes();
    }

    /// <summary>
    /// Casts a ray forward to detect doors and interacts with them if applicable.
    /// </summary>
    private void CheckForDoors()
    {
        // Define the origin of the raycast with height offset
        Vector3 rayOrigin = transform.position + Vector3.up * raycastHeightOffset;
        Vector3 rayDirection = transform.forward;

        RaycastHit hit;
        if (Physics.Raycast(rayOrigin, rayDirection, out hit, raycastDistance))
        {
            // Check if the hit object is tagged as "Door" and has a DoorController component
            if (hit.collider.CompareTag("Door") && hit.collider.TryGetComponent(out DoorController doorController))
            {
                // Check if this door is not on cooldown
                if (!doorInteractionTimes.ContainsKey(doorController))
                {
                    // Interact with the door using AIInteract, passing the fish's position and forward direction
                    doorController.AIInteract(transform.position, transform.forward);

                    // Add the door to the cooldown dictionary
                    doorInteractionTimes[doorController] = Time.time;

                    // (Optional) Debug log to confirm interaction
             //       Debug.Log($"Fish interacted with door: {doorController.gameObject.name}");

                    // (Optional) Log approach direction
                    Vector3 doorPosition = doorController.transform.position;
                    Vector3 toFish = (transform.position - doorPosition).normalized;
                    float angle = Vector3.Angle(doorController.transform.forward, toFish);
///                    Debug.Log($"Approach Angle: {angle} degrees");
                }
            }
        }

        // (Optional) Visualize the raycast in the Scene view for debugging
        Debug.DrawRay(rayOrigin, rayDirection * raycastDistance, Color.green);
    }

    /// <summary>
    /// Updates the cooldown timers for door interactions.
    /// Removes doors from the cooldown dictionary once the cooldown has elapsed.
    /// </summary>
    private void UpdateDoorInteractionTimes()
    {
        List<DoorController> doorsToRemove = new List<DoorController>();

        foreach (var entry in doorInteractionTimes)
        {
            if (Time.time - entry.Value > doorInteractionCooldown)
            {
                doorsToRemove.Add(entry.Key);
            }
        }

        // Remove doors that have completed their cooldown
        foreach (var door in doorsToRemove)
        {
            doorInteractionTimes.Remove(door);
        }
    }

    /// <summary>
    /// (Optional) Draws gizmos in the editor to visualize the raycast.
    /// </summary>
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Vector3 rayOrigin = transform.position + Vector3.up * raycastHeightOffset;
        Vector3 rayDirection = transform.forward * raycastDistance;
        Gizmos.DrawRay(rayOrigin, rayDirection);
    }
}
