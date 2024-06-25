using UnityEngine;
using System.Collections;
using System.Linq; // To use the LINQ for shuffling the spawn points
using UnityEngine.AI;

public class SlasherManager : MonoBehaviour
{
    public GameObject slasherPrefab; // Prefab of the slasher
    public Transform[] spawnPoints; // Array of possible spawn points
    public float spawnRadius = 10f; // Radius within which the player should not be present
    public float minSlasherPresenceTime = 10f; // Minimum time the slasher remains after spawning
    public float maxSlasherPresenceTime = 30f; // Maximum time the slasher remains after spawning
    public float minSpawnCooldown = 20f; // Minimum cooldown time between spawns
    public float maxSpawnCooldown = 60f; // Maximum cooldown time between spawns

    private Transform player;
    private GameObject currentSlasher;
    private bool isJumpscareActive = false; // Flag to track jumpscare state

    // Difficulty scaling parameters
    public float initialSpawnCooldown = 60f;
    public float finalSpawnCooldown = 20f;
    public float initialPresenceTime = 10f;
    public float finalPresenceTime = 30f;

    private float totalTime = 600f; // Assuming a default total time of 10 minutes (600 seconds)
    private float timeRemaining;

    private ScaryEventManager scaryEvent;

    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform;
        scaryEvent = FindObjectOfType<ScaryEventManager>();

        // Initial spawn of the slasher
        currentSlasher = Instantiate(slasherPrefab, spawnPoints[0].position, spawnPoints[0].rotation);
        currentSlasher.SetActive(false); // Initially set it inactive

        // Initial spawn for testing
        // Debug.Log("Initial spawn for testing purposes.");
        MoveSlasherToRandomSpawnPoint();
    }

    public void UpdateDifficulty(float timeRemaining)
    {
        this.timeRemaining = timeRemaining;
        if (totalTime == 0)
        {
            totalTime = timeRemaining; // Initialize totalTime if it was 0
        }
    }

    private float GetScaledValue(float initialValue, float finalValue)
    {
        float timeFraction = 1 - (timeRemaining / totalTime);
        return Mathf.Lerp(initialValue, finalValue, timeFraction);
    }

    public void MoveSlasherToRandomSpawnPoint()
    {
        //Debug.Log("Attempting to move slasher to a random spawn point.");
        if (isJumpscareActive)
        {
            Debug.Log("Jumpscare is active, slasher will not move.");
            return;
        }

        // Shuffle the spawn points array to ensure randomness
        System.Random rng = new System.Random();
        Transform[] shuffledSpawnPoints = spawnPoints.OrderBy(x => rng.Next()).ToArray();

        foreach (Transform spawnPoint in shuffledSpawnPoints)
        {
            if (Vector3.Distance(player.position, spawnPoint.position) > spawnRadius)
            {
                currentSlasher.transform.position = spawnPoint.position;
                currentSlasher.transform.rotation = spawnPoint.rotation;
                currentSlasher.SetActive(true); // Activate the slasher
                //Debug.Log("Moved slasher to a random valid spawn point and activated it.");

                // Ensure components are initialized before resetting behavior
                HashSlingingSlasherAI slasherAI = currentSlasher.GetComponent<HashSlingingSlasherAI>();
                if (slasherAI != null)
                {
                    slasherAI.InitializeComponents(); // Initialize components before resetting behavior
                    slasherAI.ResetBehavior();
                    //Debug.Log("Initialized and reset slasher AI components.");
                }

                // Initialize the slasher in the scary event
                scaryEvent.InitializeSlasher(currentSlasher, this);

                if (!scaryEvent.ShouldTriggerScaryEvent())
                {
                    StartCoroutine(DespawnSlasherAfterDelay());
                    //Debug.Log("Started coroutine to despawn slasher after delay.");
                }

                return;
            }
        }

        Debug.LogWarning("No valid spawn points available.");
    }

    public void MoveSlasher(Vector3 newPosition)
    {
        //Debug.Log("Attempting to move slasher to a new position.");
        if (currentSlasher == null)
        {
            currentSlasher = Instantiate(slasherPrefab, newPosition, Quaternion.identity);
            //Debug.Log("Instantiated new slasher at position: " + newPosition);
        }
        else
        {
            // Move the existing slasher to the new position
            currentSlasher.transform.position = newPosition;
            currentSlasher.GetComponent<NavMeshAgent>().Warp(newPosition);
            //Debug.Log("Moved existing slasher to position: " + newPosition);

            // Ensure components are initialized before resetting behavior
            HashSlingingSlasherAI slasherAI = currentSlasher.GetComponent<HashSlingingSlasherAI>();
            if (slasherAI != null)
            {
                slasherAI.InitializeComponents(); // Initialize components before resetting behavior
                slasherAI.ResetBehavior();
                //Debug.Log("Initialized and reset slasher AI components.");
            }
        }

        // Initialize the slasher in the scary event
        scaryEvent.InitializeSlasher(currentSlasher, this);

        if (scaryEvent.ShouldTriggerScaryEvent())
        {
           // Debug.Log("Triggering scary event on slasher spawn.");
            scaryEvent.TriggerScaryEvent();
            scaryEvent.ResetScaryEventFlag();
        }
    }

    private IEnumerator DespawnSlasherAfterDelay()
    {
        //Debug.Log("Starting coroutine to despawn slasher after delay.");
        float presenceTime = GetScaledValue(minSlasherPresenceTime, maxSlasherPresenceTime);
        yield return new WaitForSeconds(presenceTime);
        currentSlasher.SetActive(false); // Deactivate the slasher
       // Debug.Log("Slasher deactivated after presence time.");

        float spawnCooldown = Random.Range(minSpawnCooldown, maxSpawnCooldown);
        //Debug.Log("Waiting for spawn cooldown: " + spawnCooldown);
        yield return new WaitForSeconds(spawnCooldown);
        MoveSlasherToRandomSpawnPoint();
    }

    // Method to be called when the jumpscare starts
    public void OnJumpscareStart()
    {
        //Debug.Log("Jumpscare started.");
        isJumpscareActive = true;
    }

    // Method to be called when the jumpscare ends
    public void OnJumpscareEnd()
    {
        //Debug.Log("Jumpscare ended.");
        isJumpscareActive = false;
        // Move slasher to a new random spawn point after jumpscare ends
        //MoveSlasherToRandomSpawnPoint();
    }

    // Method to be called when the scary event ends
    public void OnScaryEventEnd()
    {
       // Debug.Log("Scary event ended.");
        // Reactivate the slasher and start the normal behavior
        //currentSlasher.SetActive(true);
        StopAllCoroutines();
        MoveSlasherToRandomSpawnPoint();
    }
}
