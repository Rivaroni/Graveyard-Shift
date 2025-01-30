using UnityEngine;
using System.Collections;
using UnityEngine.AI;

public class FishNavigator : MonoBehaviour
{
    [Header("Destination Settings")]
    [Tooltip("Assign the target destination in the Inspector.")]
    public Transform endTransform;

    [Header("Deactivation Settings")]
    [Tooltip("Optional delay before deactivating the fish after reaching the destination.")]
    public float deactivationDelay = 0f;

    // Reference to the NavMeshAgent component
    private NavMeshAgent navAgent;

    // Flag to ensure deactivation occurs only once
    private bool hasReachedDestination = false;

    void Start()
    {
        // Get the NavMeshAgent component attached to this GameObject
        navAgent = GetComponent<NavMeshAgent>();

        if (navAgent == null)
        {
            Debug.LogError("NavMeshAgent component not found on " + gameObject.name);
            return;
        }

        if (endTransform == null)
        {
            Debug.LogError("End Transform is not assigned in the Inspector.");
            return;
        }

        // Set the destination to the end transform's position
        navAgent.SetDestination(endTransform.position);
    }

    void Update()
    {
        // Check if the fish has already reached the destination to prevent repeated deactivation
        if (!hasReachedDestination && !navAgent.pathPending)
        {
            // Check if the remaining distance is less than or equal to the stopping distance
            if (navAgent.remainingDistance <= navAgent.stoppingDistance)
            {
                // Additional check to ensure the agent is not moving
                if (!navAgent.hasPath || navAgent.velocity.sqrMagnitude == 0f)
                {
                    // Mark as reached to prevent future triggers
                    hasReachedDestination = true;

                    // Optional: Add a delay before deactivating
                    if (deactivationDelay > 0f)
                    {
                        StartCoroutine(DeactivateAfterDelay(deactivationDelay));
                    }
                    else
                    {
                        DeactivateFish();
                    }
                }
            }
        }
    }

    /// <summary>
    /// Coroutine to deactivate the fish GameObject after a specified delay.
    /// </summary>
    /// <param name="delay">Time in seconds to wait before deactivation.</param>
    /// <returns>IEnumerator for coroutine.</returns>
    private IEnumerator DeactivateAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        DeactivateFish();
    }

    /// <summary>
    /// Deactivates the fish GameObject.
    /// </summary>
    private void DeactivateFish()
    {
        Debug.Log("Fish has reached the destination and is now deactivated.");
        gameObject.SetActive(false);
    }
}
