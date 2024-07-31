using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.AI;

public class DoorInteractionAI : MonoBehaviour
{
    public float doorCheckRange = 2f; // Range for checking doors
    public float doorInteractionCooldown = 2f; // Cooldown duration for door interactions
    public float doorCloseDelay = 2f; // Time to wait before closing the door
    public float doorOpenWait = 0.5f; // Time to wait before opening the door

    private NavMeshAgent agent;
    private Dictionary<DoorController, float> doorInteractionTimes; // Track interaction times for each door
    private Animator animator;
    private HashSlingingSlasherAI slasherAI; // Reference to the AI controller

    public bool WasDoorOpened { get; private set; } // Flag to indicate if a door was opened

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        slasherAI = GetComponent<HashSlingingSlasherAI>();
        doorInteractionTimes = new Dictionary<DoorController, float>();
    }

    void Update()
    {
        CheckForDoors();
        UpdateDoorInteractionTimes();
    }

    private void UpdateDoorInteractionTimes()
    {
        List<DoorController> keys = new List<DoorController>(doorInteractionTimes.Keys);

        foreach (DoorController door in keys)
        {
            if (Time.time - doorInteractionTimes[door] > doorInteractionCooldown)
            {
                doorInteractionTimes.Remove(door);
                Debug.Log($"Door interaction cooldown expired for {door.name}.");
            }
        }
    }

    public void CheckForDoors()
    {
        if (slasherAI.CurrentState == HashSlingingSlasherAI.AIState.Chasing || slasherAI.CurrentState == HashSlingingSlasherAI.AIState.Searching)
        {
            Ray ray = new Ray(transform.position + Vector3.up * 0.5f, transform.forward);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, doorCheckRange))
            {
                if (hit.collider.TryGetComponent(out DoorController doorController))
                {
                    // Check if the door is blocking the direct path to the destination
                    if (IsDoorBlockingDirectPath(doorController))
                    {
                        Debug.Log($"Door {doorController.name} is blocking the direct path.");
                        // Check if the door interaction cooldown has passed
                        if (!doorInteractionTimes.ContainsKey(doorController))
                        {
                            doorInteractionTimes[doorController] = Time.time;
                            StartCoroutine(WaitAndInteractWithDoor(doorController));
                        }
                    }
                    else
                    {
                        Debug.Log($"Door {doorController.name} is not blocking the direct path.");
                    }
                }
            }
        }
    }

    private bool IsDoorBlockingDirectPath(DoorController doorController)
    {
        Ray ray = new Ray(transform.position, transform.forward);
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit, doorCheckRange))
        {
            if (hit.collider.gameObject == doorController.gameObject)
            {
                return true;
            }
        }
        return false;
    }

    private Vector3 NearestPointOnLineSegment(Vector3 start, Vector3 end, Vector3 point)
    {
        Vector3 line = end - start;
        float lineLengthSquared = line.sqrMagnitude;
        float t = Mathf.Clamp01(Vector3.Dot(point - start, line) / lineLengthSquared);
        return start + t * line;
    }

    private IEnumerator WaitAndInteractWithDoor(DoorController doorController)
    {
        Debug.Log($"Started interacting with door {doorController.name}.");

        // Calculate a point in front of the door with an added offset
        Vector3 directionToDoor = (doorController.transform.position - transform.position).normalized;
        float offsetDistance = agent.radius + 0.5f; // Increase the offset distance to set the desired offset
        Vector3 stopPoint = doorController.transform.position - directionToDoor * offsetDistance;

        // Move the AI to the stopping point
        agent.SetDestination(stopPoint);
        agent.isStopped = false;

        // Wait until the AI reaches the stopping point
        while (agent.pathPending || agent.remainingDistance > 0.5f)
        {
            Debug.Log($"Moving towards door {doorController.name}. Remaining distance: {agent.remainingDistance}");
            yield return null;
        }

        // Ensure the AI faces the door
        Vector3 lookDirection = (doorController.transform.position - transform.position).normalized;
        Quaternion lookRotation = Quaternion.LookRotation(lookDirection);
        transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * 10f);

        // Stop the agent and wait before interacting with the door
        agent.isStopped = true;
        slasherAI.SetAnimatorState("isWalking", false); // Set the walking animation to false
        yield return new WaitForSeconds(doorOpenWait);

        // Trigger the door opening animation
        slasherAI.SetAnimatorState("openDoor", true); // Use the slasherAI's method to set the animation state

        // Interact with the door
        doorController.AIInteract(transform.position, transform.forward);
        Debug.Log($"Interacted with door {doorController.name}.");

        // Set the flag to indicate a door was opened
        WasDoorOpened = true;

        // Resume the agent's path
        agent.isStopped = false;
        agent.SetDestination(agent.destination); // Set the destination to continue along the same path
        slasherAI.SetAnimatorState("isWalking", true); // Set the walking animation to true

        // Start the auto-close coroutine
        StartCoroutine(AutoCloseDoor(doorController));

        // Ensure the AI resumes its normal animation state after opening the door
        yield return new WaitForSeconds(doorCloseDelay);
    }

    private IEnumerator AutoCloseDoor(DoorController doorController)
    {
        yield return new WaitForSeconds(doorCloseDelay);
        doorController.Interact(); // Close the door
        Debug.Log($"Auto-closed door {doorController.name}.");
    }

    public void ResetDoorOpenedFlag()
    {
        WasDoorOpened = false;
        Debug.Log("Door opened flag reset.");
    }

    public bool CheckAndHandleDoors()
    {
        Ray ray = new Ray(transform.position, transform.forward);
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit, doorCheckRange))
        {
            if (hit.collider.TryGetComponent(out DoorController doorController))
            {
                // Check if the door is in the path to the destination
                if (IsDoorBlockingDirectPath(doorController))
                {
                    Debug.Log($"Door {doorController.name} is blocking the direct path.");
                    // Check if the door interaction cooldown has passed
                    if (!doorInteractionTimes.ContainsKey(doorController))
                    {
                        doorInteractionTimes[doorController] = Time.time;
                        StartCoroutine(WaitAndInteractWithDoor(doorController));
                        return true;
                    }
                }
            }
        }
        return false;
    }
}
