using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.AI;

public class DoorInteractionAI : MonoBehaviour
{
    public float doorInteractionCooldown = 2f; // Cooldown duration for door interactions
    public float doorCloseDelay = 2f; // Time to wait before closing the door
    public float doorOpenWait = 0.5f; // Time to wait before opening the door
    public float raycastDistance = 1.5f; // Distance for the raycast to detect doors

    private NavMeshAgent agent;
    private Dictionary<DoorController, float> doorInteractionTimes; // Track interaction times for each door
    private Animator animator;
    private HashSlingingSlasherAI slasherAI; // Reference to the AI controller
    private bool canInteractWithDoors = true; // Flag to control door interactions

    public bool WasDoorOpened { get; private set; } // Flag to indicate if a door was opened

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        slasherAI = GetComponent<HashSlingingSlasherAI>();
        doorInteractionTimes = new Dictionary<DoorController, float>();

        // Verify Collider and Rigidbody setup
        if (GetComponent<Collider>() == null)
        {
            Debug.LogError("Slasher AI does not have a Collider component.");
        }

        if (GetComponent<Rigidbody>() == null || !GetComponent<Rigidbody>().isKinematic)
        {
            Debug.LogError("Slasher AI does not have a kinematic Rigidbody component.");
        }
    }

    void Update()
    {
        UpdateDoorInteractionTimes();
        if (canInteractWithDoors)
        {
            CheckForDoors();
        }
    }

    private void UpdateDoorInteractionTimes()
    {
        List<DoorController> keys = new List<DoorController>(doorInteractionTimes.Keys);

        foreach (DoorController door in keys)
        {
            if (Time.time - doorInteractionTimes[door] > doorInteractionCooldown)
            {
                doorInteractionTimes.Remove(door);
            }
        }
    }

    private void CheckForDoors()
    {
        RaycastHit hit;
        if (Physics.Raycast(transform.position + Vector3.up * 0.5f, transform.forward, out hit, raycastDistance))
        {
            if (hit.collider.CompareTag("Door") && hit.collider.TryGetComponent(out DoorController doorController))
            {
                if (!doorInteractionTimes.ContainsKey(doorController))
                {
                    doorInteractionTimes[doorController] = Time.time;
                    StartCoroutine(WaitAndInteractWithDoor(doorController));
                }
            }
        }
    }

    private IEnumerator WaitAndInteractWithDoor(DoorController doorController)
    {
        // Stop the agent and wait before interacting with the door
        agent.isStopped = true;
        slasherAI.SetAnimatorState("isWalking", false); // Set the walking animation to false

        // Determine the wait time and animation speed based on whether the AI is chasing
        float waitTime = slasherAI.IsChasing ? doorOpenWait / 2 : doorOpenWait;
        animator.SetFloat("openDoorSpeed", slasherAI.IsChasing ? 3.0f : 1.0f); // Increase the animation speed more if chasing
                                                                               // Trigger the door opening animation
        slasherAI.SetAnimatorState("openDoor", true); // Use the slasherAI's method to set the animation state

        yield return new WaitForSeconds(waitTime);


        // Interact with the door
        doorController.AIInteract(transform.position, transform.forward);

        // Set the flag to indicate a door was opened
        WasDoorOpened = true;

        // Resume the agent's path
        agent.isStopped = false;
        agent.SetDestination(agent.destination); // Set the destination to continue along the same path

        if (slasherAI.IsChasing)
        {
            slasherAI.SetAnimatorState("isWalking", false);
            slasherAI.SetAnimatorState("isRunning", true);
        }
        else
        {
            slasherAI.SetAnimatorState("isWalking", true); // Set the walking animation to true
        }
       

        // Start the auto-close coroutine
        StartCoroutine(AutoCloseDoor(doorController));

        // Ensure the AI resumes its normal animation state after opening the door
        yield return new WaitForSeconds(doorCloseDelay);

        // Reset the animation speed
        animator.SetFloat("openDoorSpeed", 1.0f); // Reset to normal speed
    }

    private IEnumerator AutoCloseDoor(DoorController doorController)
    {
        yield return new WaitForSeconds(doorCloseDelay);
        doorController.Interact(); // Close the door
    }

    public void ResetDoorOpenedFlag()
    {
        WasDoorOpened = false;
    }

    public void SetCanInteractWithDoors(bool value)
    {
        canInteractWithDoors = value;
    }
}

