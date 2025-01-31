using UnityEngine;
using System.Collections;
using UnityEngine.AI;

public class PlanktonNavigator : MonoBehaviour
{
    [Header("Waypoints Settings")]
    [Tooltip("Assign multiple waypoints in order in the Inspector.")]
    public Transform[] waypoints;

    [Header("Deactivation Settings")]
    [Tooltip("Optional delay before deactivating after reaching the final waypoint.")]
    public float deactivationDelay = 0f;

    // Reference to the NavMeshAgent component
    private NavMeshAgent navAgent;

    // Index of the current waypoint
    private int currentWaypointIndex = 0;

    // Flag to ensure deactivation occurs only once
    private bool hasDeactivated = false;

    void Start()
    {
        // Get the NavMeshAgent component attached to this GameObject
        navAgent = GetComponent<NavMeshAgent>();

        if (navAgent == null)
        {
            Debug.LogError("NavMeshAgent component not found on " + gameObject.name);
            return;
        }

        // Check if we have any waypoints
        if (waypoints == null || waypoints.Length == 0)
        {
            Debug.LogError("No waypoints assigned in the Inspector.");
            return;
        }

        // Set the destination to the first waypoint's position
        SetNextWaypoint();
    }

    void Update()
    {
        if (!hasDeactivated && !navAgent.pathPending)
        {
            // Check if the remaining distance is less than or equal to the stopping distance
            if (navAgent.remainingDistance <= navAgent.stoppingDistance)
            {
                // Additional check to ensure the agent is not moving
                if (!navAgent.hasPath || navAgent.velocity.sqrMagnitude == 0f)
                {
                    // Move to the next waypoint or deactivate if we're at the last one
                    MoveToNextWaypointOrDeactivate();
                }
            }
        }
    }

    /// <summary>
    /// Sets the NavMeshAgent's destination to the current waypoint in the list.
    /// </summary>
    private void SetNextWaypoint()
    {
        if (currentWaypointIndex < waypoints.Length)
        {
            navAgent.SetDestination(waypoints[currentWaypointIndex].position);
        }
    }

    /// <summary>
    /// Moves to the next waypoint if available, otherwise triggers deactivation.
    /// </summary>
    private void MoveToNextWaypointOrDeactivate()
    {
        currentWaypointIndex++;

        if (currentWaypointIndex < waypoints.Length)
        {
            // Set destination to the next waypoint
            SetNextWaypoint();
        }
        else
        {
            // We've reached the final waypoint, deactivate
            hasDeactivated = true;

            if (deactivationDelay > 0f)
            {
                StartCoroutine(DeactivateAfterDelay(deactivationDelay));
            }
            else
            {
                DeactivatePlankton();
            }
        }
    }

    /// <summary>
    /// Coroutine to deactivate the plankton GameObject after a specified delay.
    /// </summary>
    /// <param name="delay">Time in seconds to wait before deactivation.</param>
    /// <returns>IEnumerator for coroutine.</returns>
    private IEnumerator DeactivateAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        DeactivatePlankton();
    }

    /// <summary>
    /// Deactivates the plankton GameObject.
    /// </summary>
    private void DeactivatePlankton()
    {
        Debug.Log("Plankton has reached the final waypoint and is now deactivated.");
        gameObject.SetActive(false);
    }
}
