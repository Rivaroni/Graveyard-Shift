using UnityEngine;
using System.Collections;
using UnityEngine.AI;

public class ChocolateFishNavigator : MonoBehaviour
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

    // Flag to indicate if navigation has started
    private bool isNavigating = false;

    void Awake()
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

        // Ensure Apply Root Motion is disabled to prevent Animator from overriding NavMeshAgent
        Animator animator = GetComponentInChildren<Animator>();
        if (animator != null)
        {
            animator.applyRootMotion = false;
//            Debug.Log("Animator's Apply Root Motion has been disabled.");
        }
        else
        {
            Debug.LogWarning("Animator component not found on Chocolate Fish. Ensure Apply Root Motion is handled appropriately.");
        }
    }

    /// <summary>
    /// Initiates navigation towards the end transform.
    /// Call this method to start moving the fish.
    /// </summary>
    public void StartNavigation()
    {
        if (navAgent == null || endTransform == null)
        {
            Debug.LogError("NavMeshAgent or End Transform is not set.");
            return;
        }

        // Reset flags
        hasReachedDestination = false;
        isNavigating = true;

        // Ensure the endPoint is on the NavMesh or find a nearby valid point
        NavMeshHit hit;
        if (NavMesh.SamplePosition(endTransform.position, out hit, 1.0f, NavMesh.AllAreas))
        {
            Vector3 validEndPoint = hit.position;
            navAgent.SetDestination(validEndPoint);
            Debug.Log($"NavMeshAgent set to move to the end point at position {validEndPoint}.");
        }
        else
        {
            Debug.LogError("Cannot find a valid NavMesh position for the end point.");
            isNavigating = false;
            return;
        }
    }

    void Update()
    {
        // Only proceed if navigation has started
        if (isNavigating && !hasReachedDestination && !navAgent.pathPending)
        {
            // Check if the remaining distance is less than or equal to the stopping distance
            if (navAgent.remainingDistance <= navAgent.stoppingDistance)
            {
                // Additional check to ensure the agent is not moving
                if (!navAgent.hasPath || navAgent.velocity.sqrMagnitude == 0f)
                {
                    // Mark as reached to prevent future triggers
                    hasReachedDestination = true;
                    isNavigating = false;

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

    /// <summary>
    /// (Optional) Visualizes the path in the Scene view for debugging purposes.
    /// </summary>
    void OnDrawGizmos()
    {
        if (navAgent != null && navAgent.path != null)
        {
            Gizmos.color = Color.red;
            Vector3 previousCorner = transform.position;

            foreach (Vector3 corner in navAgent.path.corners)
            {
                Gizmos.DrawLine(previousCorner, corner);
                previousCorner = corner;
            }
        }
    }
}
