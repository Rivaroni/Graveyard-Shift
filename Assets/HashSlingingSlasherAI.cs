using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using System.Collections.Generic;

[System.Serializable]
public class WanderArea
{
    public Transform searchPoint; // The search point associated with this wander area
    public Collider wanderCollider; // The collider that defines the wander area
}

public class HashSlingingSlasherAI : MonoBehaviour
{
    public WanderArea[] wanderAreas;
    public float minSearchDuration = 2.0f; // Minimum time spent at each search point
    public float maxSearchDuration = 5.0f; // Maximum time spent at each search point
    public float chaseRange = 10f;
    public float loseSightRange = 15f;
    public float patrolSpeed = 3.5f;
    public float chaseSpeed = 5.5f;
    public float minWanderDuration = 1.0f; // Minimum time spent wandering at each point
    public float maxWanderDuration = 3.0f; // Maximum time spent wandering at each point
    public float minTimeBetweenWanderPoints = 0.5f; // Minimum time between finding new wander points
    public float maxTimeBetweenWanderPoints = 1.5f; // Maximum time between finding new wander points

    private NavMeshAgent agent;
    private Transform player;
    private bool isChasing = false;
    private bool isSearching = false;
    private WanderArea currentWanderArea;
    private DoorInteractionAI doorInteraction; // Reference to the DoorInteraction component

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        player = GameObject.FindGameObjectWithTag("Player").transform;
        doorInteraction = GetComponent<DoorInteractionAI>(); // Get the DoorInteraction component
        StartCoroutine(SearchRoutine());
    }

    void Update()
    {
        if (isChasing)
        {
            ChasePlayer();
        }
        else if (!isSearching)
        {
            CheckForPlayer();
        }

        doorInteraction.CheckForDoors(); // Check for doors in Update
    }

    private IEnumerator SearchRoutine()
    {
        while (true)
        {
            if (!isChasing)
            {
                isSearching = true;
                currentWanderArea = GetRandomWanderArea();
                agent.speed = patrolSpeed;
                agent.destination = currentWanderArea.searchPoint.position;

                while (agent.pathPending || agent.remainingDistance > 0.5f)
                {
                    CheckForPlayer();
                    if (isChasing) yield break;
                    yield return null;
                }

                float searchDuration = Random.Range(minSearchDuration, maxSearchDuration);
                yield return StartCoroutine(WanderAroundPoint(currentWanderArea, searchDuration));
                isSearching = false;
            }

            yield return null;
        }
    }

    private WanderArea GetRandomWanderArea()
    {
        if (wanderAreas.Length == 0) return null;
        int index = Random.Range(0, wanderAreas.Length);
        return wanderAreas[index];
    }

    private IEnumerator WanderAroundPoint(WanderArea wanderArea, float searchDuration)
    {
        float wanderEndTime = Time.time + searchDuration;
        Vector3 lastWanderPoint = Vector3.zero;

        while (Time.time < wanderEndTime)
        {
            Vector3 wanderTarget = GetRandomPointInWanderArea(wanderArea, lastWanderPoint);
            lastWanderPoint = wanderTarget;
            agent.destination = wanderTarget;

            float wanderDuration = Random.Range(minWanderDuration, maxWanderDuration);
            float waitTimeBetweenPoints = Random.Range(minTimeBetweenWanderPoints, maxTimeBetweenWanderPoints);

            while (agent.pathPending || agent.remainingDistance > 0.5f)
            {
                CheckForPlayer();
                if (isChasing) yield break;
                yield return null;
            }

            yield return new WaitForSeconds(wanderDuration);

            // Randomly stop and look around
            agent.isStopped = true;
            yield return new WaitForSeconds(waitTimeBetweenPoints);
            agent.isStopped = false;
        }
    }

    private Vector3 GetRandomPointInWanderArea(WanderArea wanderArea, Vector3 lastPoint)
    {
        Collider wanderCollider = wanderArea.wanderCollider;
        Vector3 randomPoint;

        // Ensure the random point is within the bounds of the wander area and not the same as the last point
        do
        {
            randomPoint = new Vector3(
                Random.Range(wanderCollider.bounds.min.x, wanderCollider.bounds.max.x),
                wanderCollider.bounds.center.y,
                Random.Range(wanderCollider.bounds.min.z, wanderCollider.bounds.max.z)
            );
        } while (!wanderCollider.bounds.Contains(randomPoint) || randomPoint == lastPoint);

        return randomPoint;
    }

    private void CheckForPlayer()
    {
        float distanceToPlayer = Vector3.Distance(player.position, transform.position);
        if (distanceToPlayer <= chaseRange)
        {
            isChasing = true;
            agent.speed = chaseSpeed;
        }
    }

    private void ChasePlayer()
    {
        agent.destination = player.position;
        float distanceToPlayer = Vector3.Distance(player.position, transform.position);
        if (distanceToPlayer > loseSightRange)
        {
            isChasing = false;
            StartCoroutine(SearchRoutine());
        }
    }

    private void OnDrawGizmosSelected()
    {
        // Draw chase range
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, chaseRange);

        // Draw lose sight range
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, loseSightRange);
    }
}
