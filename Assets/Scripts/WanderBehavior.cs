using UnityEngine;
using System.Collections;
using UnityEngine.AI;

public class WanderBehavior : MonoBehaviour
{
    public float minWanderDuration = 1.0f;
    public float maxWanderDuration = 3.0f;
    public float minTimeBetweenWanderPoints = 0.5f;
    public float maxTimeBetweenWanderPoints = 1.5f;
    public float edgeOffset = 15.0f;
    public float minDistanceFromEdge = 5.0f; // Minimum distance from the edges of the NavMesh

    private NavMeshAgent agent;
    private Animator animator;
    private HashSlingingSlasherAI slasherAI;
    private WanderArea currentWanderArea;
    private Coroutine wanderCoroutine;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        slasherAI = GetComponent<HashSlingingSlasherAI>();
    }

    public IEnumerator WanderAroundPoint(Vector3 centerPoint, float searchDuration)
    {
        slasherAI.TransitionToState(HashSlingingSlasherAI.AIState.Searching); // Set state to Searching

        Debug.Log("Started WanderAroundPoint coroutine.");

        float wanderEndTime = Time.time + searchDuration;
        Vector3 lastWanderPoint = Vector3.zero;

        while (Time.time < wanderEndTime && agent.isOnNavMesh)
        {
            if (slasherAI.CurrentState != HashSlingingSlasherAI.AIState.Searching)
            {
                Debug.Log("Stopping wander due to state change.");
                yield break; // Check if still searching
            }

            Vector3 wanderTarget = GetRandomPointAround(centerPoint, slasherAI.coneRange, lastWanderPoint);
            lastWanderPoint = wanderTarget;

            if (agent.isOnNavMesh)
            {
                agent.SetDestination(wanderTarget);
            }
            else
            {
                Debug.LogError("NavMeshAgent is not on a NavMesh while setting wander target.");
            }

            float wanderDuration = Random.Range(minWanderDuration, maxWanderDuration);
            float waitTimeBetweenPoints = Random.Range(minTimeBetweenWanderPoints, maxTimeBetweenWanderPoints);

            while (agent.isOnNavMesh && (agent.pathPending || agent.remainingDistance > 0.5f))
            {
                if (slasherAI.CurrentState != HashSlingingSlasherAI.AIState.Searching)
                {
                    Debug.Log("Stopping wander due to state change.");
                    yield break; // Check if still searching
                }

                yield return null;
            }

            // Ensure the agent has completely stopped before switching to the "looking around" animation
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            animator.SetBool("isWalking", false);

            // Wait for a frame to ensure the agent is fully stopped
            yield return new WaitForEndOfFrame();

            animator.SetBool("isLookingAround", true);
            if (slasherAI.CurrentState != HashSlingingSlasherAI.AIState.Searching)
            {
                Debug.Log("Stopping wander due to state change.");
                yield break; // Check if still searching
            }
         //   Debug.Log($"Reached wander point. Looking around for {wanderDuration} seconds.");
            yield return new WaitForSeconds(wanderDuration);

            animator.SetBool("isLookingAround", false);
            agent.isStopped = false;
            if (slasherAI.CurrentState != HashSlingingSlasherAI.AIState.Searching)
            {
                Debug.Log("Stopping wander due to state change.");
                yield break; // Check if still searching
            }
          //  Debug.Log($"Waiting {waitTimeBetweenPoints} seconds before moving to next point.");
            yield return new WaitForSeconds(waitTimeBetweenPoints);
        }

        if (slasherAI.CurrentState == HashSlingingSlasherAI.AIState.Investigating)
            yield break;

        slasherAI.TransitionToState(HashSlingingSlasherAI.AIState.Idle); // Transition back to Idle or appropriate state
        Debug.Log("Completed wander behavior.");
    }


    private Vector3 GetRandomPointAround(Vector3 origin, float radius, Vector3 lastPoint)
    {
        Vector3 randomPoint;
        NavMeshHit hit;
        for (int i = 0; i < 30; i++)
        {
            randomPoint = new Vector3(
                Random.Range(origin.x - radius, origin.x + radius),
                origin.y,
                Random.Range(origin.z - radius, origin.z + radius)
            );

            if (randomPoint == lastPoint)
                continue;

            if (NavMesh.SamplePosition(randomPoint, out hit, radius, NavMesh.AllAreas))
            {
                // Ensure the point is within the bounds with the edge offset
                if (IsPointWithinNavMeshBounds(hit.position) && IsPointFarFromEdges(hit.position))
                {
                    return hit.position;
                }
            }
        }

        return origin;
    }

    private bool IsPointWithinNavMeshBounds(Vector3 point)
    {
        NavMeshHit hit;
        NavMesh.SamplePosition(point, out hit, edgeOffset, NavMesh.AllAreas);
        return hit.position == point;
    }

    private bool IsPointFarFromEdges(Vector3 point)
    {
        NavMeshHit hit;
        if (NavMesh.SamplePosition(point, out hit, minDistanceFromEdge, NavMesh.AllAreas))
        {
            return hit.position == point;
        }
        return false;
    }

    public void SetCurrentWanderArea(WanderArea wanderArea)
    {
        currentWanderArea = wanderArea;
//        Debug.Log($"Current wander area set to {wanderArea}");
    }

    public void StopWandering()
    {
//        Debug.Log("Stop wandering called");
        if (wanderCoroutine != null)
        {
            StopCoroutine(wanderCoroutine);
            wanderCoroutine = null;
        }
        agent.isStopped = false; // Stop the agent immediately
        animator.SetBool("isWalking", false);
        animator.SetBool("isLookingAround", false);
    }

    public void StartWandering(Vector3 centerPoint, float searchDuration)
    {
        StopWandering(); // Ensure any existing wandering coroutine is stopped
        wanderCoroutine = StartCoroutine(WanderAroundPoint(centerPoint, searchDuration));
    }
}
