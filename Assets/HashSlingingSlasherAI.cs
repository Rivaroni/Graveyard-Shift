using UnityEngine;
using UnityEngine.AI;
using System.Collections;

[System.Serializable]
public class WanderArea
{
    public Transform searchPoint; // The search point associated with this wander area
    public Collider wanderCollider; // The collider that defines the wander area
}

public class HashSlingingSlasherAI : MonoBehaviour
{
    public WanderArea[] wanderAreas;
    public float searchDuration = 3.0f; // Time spent at each search point
    public float chaseRange = 10f;
    public float loseSightRange = 15f;
    public float patrolSpeed = 3.5f;
    public float chaseSpeed = 5.5f;
    public float wanderDuration = 2.0f; // Time spent wandering at each point

    private NavMeshAgent agent;
    private Transform player;
    private bool isChasing = false;
    private bool isSearching = false;
    private WanderArea currentWanderArea;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        player = GameObject.FindGameObjectWithTag("Player").transform;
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

                yield return StartCoroutine(WanderAroundPoint(currentWanderArea));
                yield return new WaitForSeconds(searchDuration);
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

    private IEnumerator WanderAroundPoint(WanderArea wanderArea)
    {
        float endTime = Time.time + searchDuration;
        while (Time.time < endTime)
        {
            Vector3 wanderTarget = GetRandomPointInWanderArea(wanderArea);

            agent.destination = wanderTarget;

            while (agent.pathPending || agent.remainingDistance > 0.5f)
            {
                CheckForPlayer();
                if (isChasing) yield break;
                yield return null;
            }

            yield return new WaitForSeconds(wanderDuration);
        }
    }

    private Vector3 GetRandomPointInWanderArea(WanderArea wanderArea)
    {
        Collider wanderCollider = wanderArea.wanderCollider;
        Vector3 randomPoint;

        // Ensure the random point is within the bounds of the wander area
        do
        {
            randomPoint = new Vector3(
                Random.Range(wanderCollider.bounds.min.x, wanderCollider.bounds.max.x),
                wanderCollider.bounds.center.y,
                Random.Range(wanderCollider.bounds.min.z, wanderCollider.bounds.max.z)
            );
        } while (!wanderCollider.bounds.Contains(randomPoint));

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
}
