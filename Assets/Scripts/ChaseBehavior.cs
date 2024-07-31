using UnityEngine;
using UnityEngine.AI;
using System.Collections;

public class ChaseBehavior : MonoBehaviour
{
    private NavMeshAgent agent;
    private Transform player;
    private Animator animator;
    private PlayerHide playerHide;
    private JumpscareHandler jumpscareHandler;
    public float chaseSpeed = 5.5f;
    public float loseSightRange = 15f;
    public float hideCheckRadius = 5f;
    private HashSlingingSlasherAI aiController;


    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        player = GameObject.FindGameObjectWithTag("Player").transform;
        playerHide = player.GetComponent<PlayerHide>();
        jumpscareHandler = GetComponent<JumpscareHandler>();
        aiController = GetComponent<HashSlingingSlasherAI>();
    }

    public void StartChase()
    {
        agent.speed = chaseSpeed;
        aiController.SetAnimatorState("isRunning", true);
        aiController.SetAnimatorState("isWalking", false);
        aiController.IsChasing = true;
        StartCoroutine(ChasePlayer());
    }

    public void StopChase()
    {
        aiController.SetAnimatorState("isRunning", false);
        aiController.SetAnimatorState("isWalking", false);
        aiController.IsChasing = false;
    }

    private IEnumerator ChasePlayer()
    {
        while (aiController.CurrentState == HashSlingingSlasherAI.AIState.Chasing)
        {
            aiController.SetAnimatorState("isWalking", false);
            if (playerHide.IsHidden)
            {
                float distanceToPlayer = Vector3.Distance(player.position, transform.position);
                if (distanceToPlayer > hideCheckRadius)
                {
                    StopChase();
                    aiController.ResumeSearch();
                }
                else
                {
                    //jumpscareHandler.TriggerJumpscare(transform.position);
                }
                yield break;
            }

            if (agent.isOnNavMesh)
            {
                NavMeshPath path = new NavMeshPath();
                if (agent.CalculatePath(player.position, path) && path.status == NavMeshPathStatus.PathComplete)
                {
                    agent.SetDestination(player.position);

                    float distanceToPlayer = Vector3.Distance(player.position, transform.position);
                    if (distanceToPlayer > loseSightRange)
                    {
                        StopChase();
                        aiController.ResumeSearch();
                        yield break;
                    }
                }
                else
                {
                    DirectChasePlayer();
                }
            }
            else
            {
                DirectChasePlayer();
            }
            yield return null;
        }
    }

    private void DirectChasePlayer()
    {
        Vector3 directionToPlayer = (player.position - transform.position).normalized;
        float step = chaseSpeed * Time.deltaTime;

        Quaternion lookRotation = Quaternion.LookRotation(directionToPlayer);
        transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * chaseSpeed);

        transform.position = Vector3.MoveTowards(transform.position, player.position, step);

        NavMeshHit hit;
        if (NavMesh.SamplePosition(transform.position, out hit, 1.0f, NavMesh.AllAreas))
        {
            if (Vector3.Distance(transform.position, hit.position) > 0.1f)
            {
                agent.Warp(hit.position);
                agent.isStopped = false;
            }
        }
        else
        {
            Debug.LogError("No valid NavMesh point found near the AI to warp.");
        }
    }

}
