using UnityEngine;
using UnityEngine.AI;

public class PlayerDetection : MonoBehaviour
{
    public float chaseRange = 10f;
    public float coneAngle = 45f;
    public float coneRange = 10f;
    public Vector3 conePosition; // Position of the cone view
    public Vector3 coneRotation; // Rotation of the cone view

    private Transform player;
    private PlayerHide playerHide;
    private HashSlingingSlasherAI slasherAI;
    private NavMeshAgent agent;
    private Animator animator;

    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player")?.transform;
        if (player == null)
        {
            Debug.LogError("Player not found in the scene.");
        }
        else
        {
            playerHide = player.GetComponent<PlayerHide>();
            if (playerHide == null)
            {
                Debug.LogError("PlayerHide component not found on the player.");
            }
        }

        slasherAI = GetComponent<HashSlingingSlasherAI>();
        if (slasherAI == null)
        {
            Debug.LogError("HashSlingingSlasherAI component not found on " + gameObject.name);
        }

        agent = GetComponent<NavMeshAgent>();
        if (agent == null)
        {
            Debug.LogError("NavMeshAgent component not found on " + gameObject.name);
        }

        animator = GetComponent<Animator>();
        if (animator == null)
        {
            Debug.LogError("Animator component not found on " + gameObject.name);
        }
    }

    public bool IsPlayerInCone()
    {
        if (playerHide == null || playerHide.IsHidden)
        {
            return false;
        }

        Vector3 coneOrigin = transform.position + transform.TransformDirection(conePosition);
        Vector3 directionToPlayer = (player.position - coneOrigin).normalized;
        float angleToPlayer = Vector3.Angle(Quaternion.Euler(coneRotation) * transform.forward, directionToPlayer);

        if (angleToPlayer < coneAngle / 2 && Vector3.Distance(coneOrigin, player.position) <= coneRange)
        {
            return true;
        }
        return false;
    }

    public void CheckForPlayer()
    {
        if (agent == null || player == null || playerHide == null || slasherAI == null)
        {
            Debug.LogError("One or more components are not initialized.");
            return;
        }

        if (agent.isOnNavMesh)
        {
            float distanceToPlayer = Vector3.Distance(player.position, transform.position);

            if (distanceToPlayer <= chaseRange)
            {
                //slasherAI.StartChase();
            }
            else if (IsPlayerInCone())
            {
            //    slasherAI.StartChase();
            }
        }
        else
        {
            Debug.LogError("NavMeshAgent is not on a NavMesh while checking for player.");
        }
    }

    void OnDrawGizmos()
    {
        if (player == null)
        {
            player = GameObject.FindGameObjectWithTag("Player")?.transform;
        }

        Vector3 coneOrigin = transform.position + transform.TransformDirection(conePosition);
        Vector3 forward = Quaternion.Euler(coneRotation) * transform.forward;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(coneOrigin, 0.5f);
        Gizmos.DrawRay(coneOrigin, forward * coneRange);

        Vector3 rightBoundary = Quaternion.Euler(0, coneAngle / 2, 0) * forward;
        Vector3 leftBoundary = Quaternion.Euler(0, -coneAngle / 2, 0) * forward;

        Gizmos.color = Color.red;
        Gizmos.DrawRay(coneOrigin, rightBoundary * coneRange);
        Gizmos.DrawRay(coneOrigin, leftBoundary * coneRange);
    }
}
