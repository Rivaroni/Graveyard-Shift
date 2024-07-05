using UnityEngine;
using UnityEngine.AI;
using System.Collections;

public class WanderBehavior : MonoBehaviour
{
    public float minWanderDuration = 1.0f;
    public float maxWanderDuration = 3.0f;
    public float minTimeBetweenWanderPoints = 0.5f;
    public float maxTimeBetweenWanderPoints = 1.5f;
    public float edgeOffset = 5.0f;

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
    public IEnumerator WanderAroundPoint(Vector3 centerPoint, float? radius, float searchDuration, System.Action onComplete)
    {
        slasherAI.TransitionToState(HashSlingingSlasherAI.AIState.Searching); // Set state to Searching

        Debug.Log("Started WanderAroundPoint coroutine.");

        float wanderEndTime = Time.time + searchDuration;
        Vector3 lastWanderPoint = Vector3.zero;

        while (Time.time < wanderEndTime && agent.isOnNavMesh)
        {
            if (slasherAI.CurrentState == HashSlingingSlasherAI.AIState.Investigating)
            {
                Debug.Log("Stopping wander due to investigation starting.");
                onComplete?.Invoke();
                yield break; // Check if investigating
            }

            Vector3 wanderTarget = radius.HasValue ? GetRandomPointAround(centerPoint, radius.Value, lastWanderPoint) : GetRandomPointInWanderArea(currentWanderArea, lastWanderPoint);
            lastWanderPoint = wanderTarget;

            if (agent.isOnNavMesh)
            {
                agent.SetDestination(wanderTarget);
//                Debug.Log($"Set new wander target to {wanderTarget}");
            }
            else
            {
                Debug.LogError("NavMeshAgent is not on a NavMesh while setting wander target.");
            }

            float wanderDuration = Random.Range(minWanderDuration, maxWanderDuration);
            float waitTimeBetweenPoints = Random.Range(minTimeBetweenWanderPoints, maxTimeBetweenWanderPoints);

            while (agent.isOnNavMesh && (agent.pathPending || (agent.isOnNavMesh && agent.remainingDistance > 0.5f)))
            {
                if (slasherAI.CurrentState == HashSlingingSlasherAI.AIState.Investigating)
                {
                    Debug.Log("Stopping wander due to investigation starting.");
                    onComplete?.Invoke();
                    yield break; // Check if investigating
                }
                yield return null;
            }

            agent.isStopped = true;
            animator.SetBool("isWalking", false);
            animator.SetBool("isLookingAround", true);
            Debug.Log($"Reached wander point. Looking around for {wanderDuration} seconds.");
            yield return new WaitForSeconds(wanderDuration);

            animator.SetBool("isLookingAround", false);
            agent.isStopped = false;
            Debug.Log($"Waiting {waitTimeBetweenPoints} seconds before moving to next point.");
            yield return new WaitForSeconds(waitTimeBetweenPoints);
        }

        onComplete?.Invoke();
        slasherAI.TransitionToState(HashSlingingSlasherAI.AIState.Idle); // Transition back to Idle or appropriate state
        Debug.Log("Completed wander behavior.");
    }

    public void StartWandering(Vector3 centerPoint, float? radius, float searchDuration, System.Action onComplete)
    {
        StopWandering(); // Stop any existing wandering coroutine
        wanderCoroutine = StartCoroutine(WanderAroundPoint(centerPoint, radius, searchDuration, onComplete));
    }



    private Vector3 GetRandomPointInWanderArea(WanderArea wanderArea, Vector3 lastPoint)
    {
//        Debug.Log("GET RANDOM POINT IN WANDER AREA CALLED");
        Collider wanderCollider = wanderArea.wanderCollider;
        Vector3 randomPoint;

        do
        {
            randomPoint = new Vector3(
                Random.Range(wanderCollider.bounds.min.x + edgeOffset, wanderCollider.bounds.max.x - edgeOffset),
                wanderCollider.bounds.center.y,
                Random.Range(wanderCollider.bounds.min.z + edgeOffset, wanderCollider.bounds.max.z - edgeOffset)
            );
        } while (!wanderCollider.bounds.Contains(randomPoint) || randomPoint == lastPoint);

        return randomPoint;
    }

    private Vector3 GetRandomPointAround(Vector3 origin, float radius, Vector3 lastPoint)
    {
       // Debug.Log("GET RANDOM POINT AROUND AREA CALLED");
        Vector3 randomPoint;

        do
        {
            randomPoint = new Vector3(
                Random.Range(origin.x - radius, origin.x + radius),
                origin.y,
                Random.Range(origin.z - radius, origin.z + radius)
            );
        } while (randomPoint == lastPoint);

        NavMeshHit hit;
        NavMesh.SamplePosition(randomPoint, out hit, radius, NavMesh.AllAreas);
        return hit.position;
    }

    public void SetCurrentWanderArea(WanderArea wanderArea)
    {
        currentWanderArea = wanderArea;
        Debug.Log($"Current wander area set to {wanderArea}");
    }

    public void StopWandering()
    {
        if (wanderCoroutine != null)
        {
            StopCoroutine(wanderCoroutine);
            wanderCoroutine = null;
        }
    }

}
