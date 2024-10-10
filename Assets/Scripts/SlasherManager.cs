using UnityEngine;
using System.Collections;
using System.Linq;
using UnityEngine.AI;
using System.Collections.Generic;

public class SlasherManager : MonoBehaviour
{
    public GameObject slasherPrefab;
    public Transform[] spawnPoints;
    public float spawnRadius = 20f;
    public float minSlasherPresenceTime = 10f;
    public float maxSlasherPresenceTime = 30f;
    public float minSpawnCooldown = 20f;
    public float maxSpawnCooldown = 60f;

    private Transform player;
    private GameObject currentSlasher;
    private bool isJumpscareActive = false;

   // public float initialSpawnCooldown = 60f;
    public float finalSpawnCooldown = 20f;
    public float initialPresenceTime = 10f;
    public float finalPresenceTime = 30f;

    private float totalTime = 600f;
    private float timeRemaining;

    private ScaryEventManager scaryEvent;
    private Transform lastSpawnPoint;
    private Camera mainCamera;
    public GameObject poofParticlePrefab;
    public LightFlickeringManager lightFlickeringManager;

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
                AudioManager.Instance.PlaySFXFromSource(kvp.Value, currentSlasher.GetComponent<AudioSource>(), 1f);
                break;
            }
        }
    }

    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform;
        mainCamera = GameObject.FindGameObjectWithTag("Main").GetComponent<Camera>();
        scaryEvent = FindObjectOfType<ScaryEventManager>();

        currentSlasher = Instantiate(slasherPrefab, spawnPoints[0].position, spawnPoints[0].rotation);
        currentSlasher.SetActive(true);
        if(scaryEvent != null)
            scaryEvent.InitializeSlasher(currentSlasher, this);

        StartCoroutine(SlasherSetup());

        // Trigger a random scary event within the first 10 seconds
        scaryEvent.TriggerInitialScaryEvent();
    }

    private IEnumerator SlasherSetup()
    {
        yield return new WaitForSeconds(0.3f);
        currentSlasher.SetActive(false);
    }

    public void UpdateDifficulty(float timeRemaining)
    {
        this.timeRemaining = timeRemaining;
        if (totalTime == 0)
        {
            totalTime = timeRemaining;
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

        lightFlickeringManager.BeginFlickeringPhase();

        var validSpawnPoints = spawnPoints
            .Where(sp => Vector3.Distance(player.position, sp.position) > spawnRadius && sp != lastSpawnPoint && !IsPointInView(sp.position))
            .OrderBy(sp => Vector3.Distance(player.position, sp.position))
            .ToArray();

        Transform closestSpawnPoint = (validSpawnPoints.Length > 0)
            ? validSpawnPoints.First()
            : spawnPoints
                .Where(sp => Vector3.Distance(player.position, sp.position) > spawnRadius && sp != lastSpawnPoint)
                .OrderBy(sp => Vector3.Distance(player.position, sp.position))
                .FirstOrDefault();

        if (closestSpawnPoint == null)
        {
            closestSpawnPoint = spawnPoints.OrderBy(sp => Vector3.Distance(player.position, sp.position)).First();
        }

        currentSlasher.transform.position = closestSpawnPoint.position;
        currentSlasher.transform.rotation = closestSpawnPoint.rotation;
        currentSlasher.SetActive(true);

        lastSpawnPoint = closestSpawnPoint;

        HashSlingingSlasherAI slasherAI = currentSlasher.GetComponent<HashSlingingSlasherAI>();
        if (slasherAI != null)
        {
            slasherAI.InitializeComponents();
            slasherAI.ResetBehavior();
        }

        scaryEvent.InitializeSlasher(currentSlasher, this);

        if (ScaryEventManager.isScaryEventActive)
        {
            Debug.Log("Scary event spawn happening play scary event sfx here");
        }
        else
        {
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
            currentSlasher.transform.position = newPosition;
            currentSlasher.GetComponent<NavMeshAgent>().Warp(newPosition);

            HashSlingingSlasherAI slasherAI = currentSlasher.GetComponent<HashSlingingSlasherAI>();
            if (slasherAI != null)
            {
                slasherAI.InitializeComponents();
                slasherAI.ResetBehavior();
            }
        }

        scaryEvent.InitializeSlasher(currentSlasher, this);

        if (scaryEvent.ShouldTriggerScaryEvent())
        {
            scaryEvent.TriggerScaryEvent();
            scaryEvent.ResetScaryEventFlag();
        }
    }

    public void DespawnSlasherAfterDelayPublic()
    {
        Debug.Log("DespawnSlasherAfterDelayPublic called");
        StartCoroutine(DespawnSlasherAfterDelay());
    }

    public void DespawnCurrentSlasher()
    {
        if(currentSlasher != null)
        {
            currentSlasher.SetActive(false);
        }
    }

    private IEnumerator DespawnSlasherAfterDelay()
    {
        if (!ScaryEventManager.isScaryEventActive)
        {
            // Get a random value between minSlasherPresenceTime and maxSlasherPresenceTime
            float presenceTime = Random.Range(minSlasherPresenceTime, maxSlasherPresenceTime);
            Debug.Log($"Presence time: {presenceTime} seconds");
            yield return new WaitForSeconds(presenceTime);

            // Play poof particle and SFX
            PlayPoofParticle(currentSlasher.transform.position);

            HashSlingingSlasherAI slasherAI = currentSlasher.GetComponent<HashSlingingSlasherAI>();
            if (slasherAI != null)
            {
                slasherAI.InitializeComponents();
                slasherAI.ResetBehavior();
            }
            currentSlasher.SetActive(false);

            float spawnCooldown = Random.Range(minSpawnCooldown, maxSpawnCooldown);
            Debug.Log($"Spawn cooldown: {spawnCooldown} seconds");
            yield return new WaitForSeconds(spawnCooldown);
            MoveSlasherToClosestSpawnPoint();
        }
    }


    public void PlayPoofParticle(Vector3 position)
    {
        if (poofParticlePrefab != null)
        {
            Vector3 poofPosition = position + new Vector3(0, 2f, 0);
            GameObject poofInstance = Instantiate(poofParticlePrefab, poofPosition, Quaternion.identity);

            // Get the ParticleSystem component and calculate the duration
            ParticleSystem poofParticleSystem = poofInstance.GetComponent<ParticleSystem>();
            if (poofParticleSystem != null)
            {
                float particleDuration = poofParticleSystem.main.duration + poofParticleSystem.main.startLifetime.constantMax;
                Destroy(poofInstance, particleDuration + 0.5f);
            }
            else
            {
                // If there's no ParticleSystem component, destroy the object after a default duration
                Destroy(poofInstance, 1f); // Adjust this value if needed
            }
        }
    }


    public void OnJumpscareStart()
    {
        isJumpscareActive = true;
    }

    public void OnJumpscareEnd()
    {
        isJumpscareActive = false;
    }

    public void OnScaryEventEnd()
    {
        StopAllCoroutines();

        // Pick a random value between minSpawnCooldown and maxSpawnCooldown
        float spawnCooldown = Random.Range(minSpawnCooldown, maxSpawnCooldown);
        Debug.Log($"Next spawn cooldown: {spawnCooldown} seconds");

        // Wait for the cooldown before moving the slasher
        StartCoroutine(SpawnSlasherAfterCooldown(spawnCooldown));
    }

    private IEnumerator SpawnSlasherAfterCooldown(float cooldown)
    {
        yield return new WaitForSeconds(cooldown);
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

    public void SpawnSlasherForEscape(Transform spawnPoint)
    {
        StopAllCoroutines();

        if (currentSlasher == null)
        {
            currentSlasher = Instantiate(slasherPrefab, spawnPoint.position, spawnPoint.rotation);
        }
        else
        {
            currentSlasher.transform.position = spawnPoint.position;
            currentSlasher.transform.rotation = spawnPoint.rotation;
            currentSlasher.GetComponent<NavMeshAgent>().Warp(spawnPoint.position);
        }

        currentSlasher.SetActive(true);

        HashSlingingSlasherAI slasherAI = currentSlasher.GetComponent<HashSlingingSlasherAI>();
        if (slasherAI != null)
        {
            slasherAI.InitializeComponents();
            slasherAI.ResetBehavior();
            slasherAI.StartChasingPlayer(); // Make the slasher start chasing the player immediately

            ChaseBehavior chaseBehavior = slasherAI.GetComponent<ChaseBehavior>();
            if (chaseBehavior != null)
            {
                chaseBehavior.SetHighLoseSightRange(); // Set a high lose sight range
            }
        }

        scaryEvent.InitializeSlasher(currentSlasher, this);
        PlaySpawnSFX(spawnPoint);
    }
}
