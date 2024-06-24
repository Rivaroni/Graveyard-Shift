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
    private bool isChasing = false;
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
        isChasing = true;
        agent.speed = chaseSpeed;
        animator.SetBool("isRunning", true);
        aiController.isChasing = true;
        ChasePlayer();
    }

    public void StopChase()
    {
        isChasing = false;
        animator.SetBool("isRunning", false);
        aiController.isChasing = false;
    }

    private void ChasePlayer()
    {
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
                jumpscareHandler.TriggerJumpscare(transform.position);
            }
            return;
        }

        if (agent.isOnNavMesh)
        {
            NavMeshPath path = new NavMeshPath();
            if (agent.CalculatePath(player.position, path) && path.status == NavMeshPathStatus.PathComplete)
            {
                agent.SetDestination(player.position);
                Debug.Log("Chase path set to player position.");

                float distanceToPlayer = Vector3.Distance(player.position, transform.position);
                if (distanceToPlayer > loseSightRange)
                {
                    StopChase();
                    aiController.ResumeSearch();
                }
            }
            else
            {
                Debug.LogWarning("Failed to calculate path to player. Falling back to direct chase.");
                DirectChasePlayer();
            }
        }
        else
        {
            Debug.LogError("NavMeshAgent is not on a NavMesh while trying to chase player.");
            DirectChasePlayer();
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
            agent.Warp(hit.position);
            agent.isStopped = false;
            Debug.Log("Warped agent to valid NavMesh position after direct chase.");
        }
        else
        {
            Debug.LogError("No valid NavMesh point found near the AI to warp.");
        }
    }

}
