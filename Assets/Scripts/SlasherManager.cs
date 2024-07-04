using UnityEngine;
using System.Collections;
using System.Linq; // To use the LINQ for shuffling the spawn points
using UnityEngine.AI;
using System.Collections.Generic;

public class SlasherManager : MonoBehaviour
{
    public GameObject slasherPrefab; // Prefab of the slasher
    public Transform[] spawnPoints; // Array of possible spawn points
    public float spawnRadius = 20f; // Radius within which the player should not be present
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
    private Transform lastSpawnPoint; // Track the last spawn point
    private Camera mainCamera;

    // Dictionary to map spawn points to sound effects
    private Dictionary<string, string> spawnPointSFXMap = new Dictionary<string, string>
{
    { "DiningSpawnPoint", "sfx_diningspawn" },
    { "GarbageSpawnPoint", "sfx_garbagespawn" },
    { "OfficeSpawnPoint", "sfx_officespawn" },
    { "KitchenSpawnPoint", "sfx_kitchenspawn" },
    { "BathroomSpawnPoint", "sfx_bathroomspawn" }
};
    private void PlaySpawnSFX(Transform spawnPoint)
    {
        foreach (var kvp in spawnPointSFXMap)
        {
            if (spawnPoint.name.Contains(kvp.Key))
            {
//                Debug.Log("playing : " + kvp.Value);
                AudioManager.Instance.PlaySFXFromSource(kvp.Value, currentSlasher.GetComponent<AudioSource>(),0.3f);
                break;
            }
        }
    }


    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform;
        mainCamera = GameObject.FindGameObjectWithTag("Main").GetComponent<Camera>(); // Get the reference to the main camera
        scaryEvent = FindObjectOfType<ScaryEventManager>();

        // Initial spawn of the slasher
        currentSlasher = Instantiate(slasherPrefab, spawnPoints[0].position, spawnPoints[0].rotation);
        currentSlasher.SetActive(true); // Initially set it inactive

        // Start the initial spawn cooldown coroutine
        StartCoroutine(InitialSpawnCooldown());
    }


    private IEnumerator InitialSpawnCooldown()
    {
        yield return new WaitForSeconds(1f);
        currentSlasher.SetActive(false);

        yield return new WaitForSeconds(initialSpawnCooldown);
        MoveSlasherToClosestSpawnPoint();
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

    public void MoveSlasherToClosestSpawnPoint()
    {
        if (isJumpscareActive)
        {
            Debug.Log("Jumpscare is active, slasher will not move.");
            return;
        }

        // Filter the spawn points to ensure they are outside the spawn radius and not in view of the player's camera
        var validSpawnPoints = spawnPoints
            .Where(sp => Vector3.Distance(player.position, sp.position) > spawnRadius && sp != lastSpawnPoint && !IsPointInView(sp.position))
            .OrderBy(sp => Vector3.Distance(player.position, sp.position))
            .ToArray();

        // Debug log for valid spawn points
        // Debug.Log($"Found {validSpawnPoints.Length} valid spawn points outside the spawn radius and player's view.");

        // If no valid spawn points are found, use the closest one that is outside the spawn radius
        Transform closestSpawnPoint = (validSpawnPoints.Length > 0)
            ? validSpawnPoints.First()
            : spawnPoints
                .Where(sp => Vector3.Distance(player.position, sp.position) > spawnRadius && sp != lastSpawnPoint)
                .OrderBy(sp => Vector3.Distance(player.position, sp.position))
                .FirstOrDefault();

        // If still no valid spawn points are found, use the closest one available
        if (closestSpawnPoint == null)
        {
            closestSpawnPoint = spawnPoints.OrderBy(sp => Vector3.Distance(player.position, sp.position)).First();
        }

        // Debug.Log($"Selected spawn point at position: {closestSpawnPoint.position}");

        currentSlasher.transform.position = closestSpawnPoint.position;
        currentSlasher.transform.rotation = closestSpawnPoint.rotation;
        currentSlasher.SetActive(true); // Activate the slasher

        // Update the last spawn point
        lastSpawnPoint = closestSpawnPoint;

        // Ensure components are initialized before resetting behavior
        HashSlingingSlasherAI slasherAI = currentSlasher.GetComponent<HashSlingingSlasherAI>();
        if (slasherAI != null)
        {
            slasherAI.InitializeComponents(); // Initialize components before resetting behavior
            slasherAI.ResetBehavior();
        }

        // Initialize the slasher in the scary event
        scaryEvent.InitializeSlasher(currentSlasher, this);

        if(ScaryEventManager.isScaryEventActive)
        {
            Debug.Log("Scary event spawn happening play scary event sfx here");
        }
        else
        {
//            Debug.Log("Play spawnpoint sfx");
            PlaySpawnSFX(lastSpawnPoint);
        }

        if (!scaryEvent.ShouldTriggerScaryEvent())
        {
            StartCoroutine(DespawnSlasherAfterDelay());
        }

    }


    public void MoveSlasher(Vector3 newPosition)
    {
        if (currentSlasher == null)
        {
            currentSlasher = Instantiate(slasherPrefab, newPosition, Quaternion.identity);
        }
        else
        {
            // Move the existing slasher to the new position
            currentSlasher.transform.position = newPosition;
            currentSlasher.GetComponent<NavMeshAgent>().Warp(newPosition);

            // Ensure components are initialized before resetting behavior
            HashSlingingSlasherAI slasherAI = currentSlasher.GetComponent<HashSlingingSlasherAI>();
            if (slasherAI != null)
            {
                slasherAI.InitializeComponents(); // Initialize components before resetting behavior
                slasherAI.ResetBehavior();
            }
        }

        // Initialize the slasher in the scary event
        scaryEvent.InitializeSlasher(currentSlasher, this);

        if (scaryEvent.ShouldTriggerScaryEvent())
        {
            scaryEvent.TriggerScaryEvent();
            scaryEvent.ResetScaryEventFlag();
        }
    }

    private IEnumerator DespawnSlasherAfterDelay()
    {
        if (!ScaryEventManager.isScaryEventActive)
        {
            float presenceTime = GetScaledValue(minSlasherPresenceTime, maxSlasherPresenceTime);
//            Debug.Log($"Slasher will despawn after {presenceTime} seconds.");
            yield return new WaitForSeconds(presenceTime);
            HashSlingingSlasherAI slasherAI = currentSlasher.GetComponent<HashSlingingSlasherAI>();
            if (slasherAI != null)
            {
                slasherAI.InitializeComponents(); // Initialize components before resetting behavior
                slasherAI.ResetBehavior();
            }
            currentSlasher.SetActive(false); // Deactivate the slasher

            float spawnCooldown = Random.Range(minSpawnCooldown, maxSpawnCooldown);
//            Debug.Log($"Slasher will respawn after a cooldown of {spawnCooldown} seconds.");
            yield return new WaitForSeconds(spawnCooldown);
            MoveSlasherToClosestSpawnPoint();
        }
    }


    // Method to be called when the jumpscare starts
    public void OnJumpscareStart()
    {
        isJumpscareActive = true;
    }

    // Method to be called when the jumpscare ends
    public void OnJumpscareEnd()
    {
        isJumpscareActive = false;
    }

    // Method to be called when the scary event ends
    public void OnScaryEventEnd()
    {
        StopAllCoroutines();
        MoveSlasherToClosestSpawnPoint();
    }

    private bool IsPointInView(Vector3 point)
    {
        if (mainCamera == null)
        {
            Debug.LogError("Main camera not found!");
            return false;
        }

        Vector3 viewportPoint = mainCamera.WorldToViewportPoint(point);
        return viewportPoint.x >= 0 && viewportPoint.x <= 1 && viewportPoint.y >= 0 && viewportPoint.y <= 1 && viewportPoint.z > 0;
    }



    void OnDrawGizmos()
    {
        if (player != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(player.position, spawnRadius);
        }
    }
}
