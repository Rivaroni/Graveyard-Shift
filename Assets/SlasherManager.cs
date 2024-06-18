using UnityEngine;
using System.Collections;
using System.Linq; // To use the LINQ for shuffling the spawn points

public class SlasherManager : MonoBehaviour
{
    public GameObject slasherPrefab; // Prefab of the slasher
    public Transform[] spawnPoints; // Array of possible spawn points
    public Transform krustyKrabWindow; // Position near the Krusty Krab window
    public float spawnRadius = 10f; // Radius within which the player should not be present
    public float minScaryEventCooldown = 20f; // Minimum cooldown time between scary events
    public float maxScaryEventCooldown = 60f; // Maximum cooldown time between scary events
    public float minSlasherPresenceTime = 10f; // Minimum time the slasher remains after spawning
    public float maxSlasherPresenceTime = 30f; // Maximum time the slasher remains after spawning
    public float minInitialScaryEventDelay = 30f; // Minimum delay before the first scary event
    public float minSpawnCooldown = 20f; // Minimum cooldown time between spawns
    public float maxSpawnCooldown = 60f; // Maximum cooldown time between spawns

    private Transform player;
    private float lastScaryEventTime;
    private GameObject currentSlasher;
    private bool firstEventTriggered = false;

    // Difficulty scaling parameters
    public float initialSpawnCooldown = 60f;
    public float finalSpawnCooldown = 20f;
    public float initialPresenceTime = 10f;
    public float finalPresenceTime = 30f;

    private float totalTime = 600f; // Assuming a default total time of 10 minutes (600 seconds)
    private float timeRemaining;

    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform;
        lastScaryEventTime = -maxScaryEventCooldown; // Allow an immediate first event

        // Initial spawn for testing
        Debug.Log("Initial spawn for testing purposes.");
        SpawnSlasher();
    }

    void Update()
    {
        if (!firstEventTriggered && Time.time >= minInitialScaryEventDelay)
        {
            firstEventTriggered = true;
            StartCoroutine(TriggerScaryEvent());
            lastScaryEventTime = Time.time;
        }

        float cooldownTime = Random.Range(minScaryEventCooldown, maxScaryEventCooldown);
        if (firstEventTriggered && Time.time - lastScaryEventTime >= cooldownTime)
        {
            Debug.Log("Triggering a scary event.");
            StartCoroutine(TriggerScaryEvent());
            lastScaryEventTime = Time.time;
        }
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

    public void SpawnSlasher()
    {
        if (currentSlasher != null)
        {
            Debug.Log("Slasher is already spawned.");
            return;
        }

        // Shuffle the spawn points array to ensure randomness
        System.Random rng = new System.Random();
        Transform[] shuffledSpawnPoints = spawnPoints.OrderBy(x => rng.Next()).ToArray();

        foreach (Transform spawnPoint in shuffledSpawnPoints)
        {
            if (Vector3.Distance(player.position, spawnPoint.position) > spawnRadius)
            {
                currentSlasher = Instantiate(slasherPrefab, spawnPoint.position, spawnPoint.rotation);
                Debug.Log($"Slasher spawned at {spawnPoint.position}");
                StartCoroutine(DespawnSlasherAfterDelay());
                return;
            }
        }

        Debug.LogWarning("No valid spawn points available.");
    }

    private IEnumerator DespawnSlasherAfterDelay()
    {
        float presenceTime = GetScaledValue(minSlasherPresenceTime, maxSlasherPresenceTime);
        Debug.Log($"Slasher will despawn after {presenceTime} seconds.");
        yield return new WaitForSeconds(presenceTime);
        if (currentSlasher != null)
        {
            Debug.Log("Despawning slasher.");
            Destroy(currentSlasher);
            currentSlasher = null;

            float spawnCooldown = Random.Range(minSpawnCooldown, maxSpawnCooldown);
            Debug.Log($"Next slasher spawn in {spawnCooldown} seconds.");
            yield return new WaitForSeconds(spawnCooldown);
            SpawnSlasher();
        }
    }

    private IEnumerator TriggerScaryEvent()
    {
        // Ensure slasher is present for the scary event
        if (currentSlasher == null)
        {
            Debug.Log("Spawning slasher for scary event at Krusty Krab window.");
            yield return SpawnAtKrustyKrabWindow();
        }
        else
        {
            int eventIndex = Random.Range(0, 1); // Add more events as needed
            switch (eventIndex)
            {
                case 0:
                    Debug.Log("Scary event: slasher at Krusty Krab window.");
                    yield return SpawnAtKrustyKrabWindow();
                    break;
            }
        }
    }

    private IEnumerator SpawnAtKrustyKrabWindow()
    {
        // Ensure player is not too close to the window
        if (Vector3.Distance(player.position, krustyKrabWindow.position) > spawnRadius)
        {
            if (currentSlasher != null)
            {
                Destroy(currentSlasher);
            }
            currentSlasher = Instantiate(slasherPrefab, krustyKrabWindow.position, krustyKrabWindow.rotation);
            Debug.Log("Slasher spawned at Krusty Krab window.");
            PlayScarySound();
            yield return new WaitForSeconds(2.0f); // Adjust time as needed
            // Add any additional effects like making the slasher move towards the window or other animations
            StartCoroutine(DespawnSlasherAfterDelay());
        }
    }

    private void PlayScarySound()
    {
        // Add your code to play a scary sound effect
        AudioSource audioSource = GetComponent<AudioSource>();
        if (audioSource != null)
        {
            audioSource.Play();
            Debug.Log("Playing scary sound.");
        }
    }
}
