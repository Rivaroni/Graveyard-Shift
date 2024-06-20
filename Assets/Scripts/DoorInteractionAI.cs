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

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        doorInteractionTimes = new Dictionary<DoorController, float>();
    }

    public void CheckForDoors()
    {
        Ray ray = new Ray(transform.position + Vector3.up * 0.5f, transform.forward);
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit, doorCheckRange))
        {
            if (hit.collider.TryGetComponent(out DoorController doorController))
            {
                // Check if the door is in the path to the destination
                if (IsDoorInPath(doorController))
                {
                    // Check if the door interaction cooldown has passed
                    if (!doorInteractionTimes.ContainsKey(doorController) || Time.time - doorInteractionTimes[doorController] > doorInteractionCooldown)
                    {
                        doorInteractionTimes[doorController] = Time.time;
                        StartCoroutine(WaitAndInteractWithDoor(doorController));
                    }
                }
            }
        }
    }

    private bool IsDoorInPath(DoorController doorController)
    {
        NavMeshPath path = new NavMeshPath();
        agent.CalculatePath(agent.destination, path);

        foreach (Vector3 corner in path.corners)
        {
            if (Vector3.Distance(corner, doorController.transform.position) < agent.radius)
            {
                return true;
            }
        }

        return false;
    }

    private IEnumerator WaitAndInteractWithDoor(DoorController doorController)
    {
        agent.isStopped = true; // Stop the agent
        yield return new WaitForSeconds(doorOpenWait);

        // Trigger the door opening animation
        animator.SetTrigger("openDoor");

        doorController.AIInteract(transform.position, transform.forward); // Use AIInteract method
        agent.isStopped = false; // Resume the agent
        StartCoroutine(AutoCloseDoor(doorController)); // Start the auto-close coroutine
    }

    private IEnumerator AutoCloseDoor(DoorController doorController)
    {
        yield return new WaitForSeconds(doorCloseDelay);
        doorController.Interact(); // Close the door
    }
}
