using UnityEngine;
using System.Collections;
using System.Linq;
using UnityEngine.AI;
using System.Collections.Generic;

public enum SlasherPhase
{
    Intro,
    WindowEvent,
    NormalRandom,
    PowerOutage,
    // Add more phases as needed, e.g. EndGame, ...
}

public class SlasherManager : MonoBehaviour
{
    [Header("References")]
    public GameObject slasherPrefab;
    public Transform[] spawnPoints;
    public GameObject poofParticlePrefab;
    public LightFlickeringManager lightFlickeringManager;
    public Camera mainCamera; // For checking if spawn point is in view

    [Header("Spawn/Despawn Settings")]
    public float spawnRadius = 20f;              // Player must be at least this distance from spawn point
    public float minSlasherPresenceTime = 10f;   // Random presence time (slasher stays)
    public float maxSlasherPresenceTime = 30f;
    public float minSpawnCooldown = 20f;         // Random cooldown (slasher away)
    public float maxSpawnCooldown = 60f;

    [Header("Runtime Info")]
    public SlasherPhase CurrentPhase = SlasherPhase.Intro;

    private Transform player;
    private GameObject currentSlasher;
    private Transform lastSpawnPoint;
    private bool isJumpscareActive = false;

    // We’ll use this to skip random despawn if forced to stay
    private bool overrideSpawnDespawn = false;

    private ScaryEventManager scaryEvent; // If you still want to interact w/ events

    // If you have SFX mapped to spawnPoints by name
    private Dictionary<string, string> spawnPointSFXMap = new Dictionary<string, string>
    {
        { "DiningSpawnPoint", "sfx_diningspawn" },
        { "GarbageSpawnPoint", "sfx_garbagespawn" },
        { "OfficeSpawnPoint", "sfx_officespawn" },
        { "KitchenSpawnPoint", "sfx_kitchenspawn" },
        { "BathroomSpawnPoint", "sfx_bathroomspawn" }
    };

    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform;
        scaryEvent = FindObjectOfType<ScaryEventManager>();

        // Optionally: spawn the slasher object once, keep it around
        currentSlasher = Instantiate(slasherPrefab, spawnPoints[0].position, spawnPoints[0].rotation);
        scaryEvent.InitializeSlasher(currentSlasher, this);
        currentSlasher.SetActive(false);

        SetPhase(SlasherPhase.Intro);
    }

    // =============================
    //       PHASE MANAGEMENT
    // =============================
    public void SetPhase(SlasherPhase newPhase)
    {
        Debug.Log("[SlasherManager] Switching to phase: " + newPhase);
        CurrentPhase = newPhase;

        // If we do transitions that require immediate forced spawn:
        switch (CurrentPhase)
        {
            case SlasherPhase.Intro:
                scaryEvent.TriggerIntroEventCustom();
                break;

            case SlasherPhase.WindowEvent:
                scaryEvent.TriggerWindowEvent();
                break;

            case SlasherPhase.NormalRandom:
                // Now we revert to random logic. Start random spawn cycle if you like:
                StartCoroutine(DespawnSlasherAfterDelay());
                break;

            case SlasherPhase.PowerOutage:
                // Force the slasher to stay spawned. No despawn until we exit this phase
                // ForceSpawnAt(powerOutageSpawnPoint, doNotDespawn:true);
                break;
        }
    }

    // =============================
    //       FORCED SPAWN
    // =============================
    /// <summary>
    /// Force a spawn at a specific point, optionally skipping future despawns until EndForcedSpawn() is called.
    /// Example usage: SlasherPhase.Intro or SlasherPhase.PowerOutage
    /// </summary>
    public void ForceSpawnAt(Transform spawnPoint, bool doNotDespawn)
    {
        StopAllCoroutines();
        overrideSpawnDespawn = doNotDespawn;

        // Actually place the slasher
        if (currentSlasher == null)
        {
            currentSlasher = Instantiate(slasherPrefab, spawnPoint.position, spawnPoint.rotation);
        }
        else
        {
            currentSlasher.transform.position = spawnPoint.position;
            currentSlasher.transform.rotation = spawnPoint.rotation;
            // If using NavMeshAgent, do a Warp:
            var agent = currentSlasher.GetComponent<NavMeshAgent>();
            if (agent != null && agent.isOnNavMesh)
                agent.Warp(spawnPoint.position);
        }

        currentSlasher.SetActive(true);
        lastSpawnPoint = spawnPoint;

        // Re-init AI
        HashSlingingSlasherAI slasherAI = currentSlasher.GetComponent<HashSlingingSlasherAI>();
        if (slasherAI != null)
        {
            slasherAI.InitializeComponents();
            slasherAI.ResetBehavior();
        }

        // If we want to inform the scary event system:
        if (scaryEvent != null)
        {
            scaryEvent.InitializeSlasher(currentSlasher, this);
        }

        Debug.Log($"[SlasherManager] ForceSpawnAt '{spawnPoint.name}'. doNotDespawn={doNotDespawn}");
    }

    /// <summary>
    /// Call this after your forced event is done, so random logic can resume.
    /// If the slasher is currently alive, it will eventually despawn in the random cycle.
    /// </summary>
    public void EndForcedSpawn()
    {
        overrideSpawnDespawn = false;
        Debug.Log("[SlasherManager] EndForcedSpawn called. Slasher can despawn again.");

        // If you want the slasher to despawn immediately and re-start the cycle:
        StartCoroutine(DespawnSlasherAfterDelay());
    }

    // =============================
    //    RANDOM SPAWN / DESPAWN
    // =============================
    /// <summary>
    /// Normal method that spawns the slasher at the nearest valid spawn point,
    /// then calls the random presence time & cooldown logic.
    /// </summary>
    public void MoveSlasherToClosestSpawnPoint()
    {
        // If we’re in a forced mode, ignore random calls
        if (overrideSpawnDespawn)
        {
            Debug.Log("[SlasherManager] overrideSpawnDespawn=true, skipping random spawn.");
            return;
        }

        // Flicker lights if you want
        if (lightFlickeringManager != null)
        {
            lightFlickeringManager.BeginFlickeringPhase();
        }

        // 1) Filter spawn points that are not too close, not the last spawn, and not in camera view
        var validSpawnPoints = spawnPoints
            .Where(sp => Vector3.Distance(player.position, sp.position) > spawnRadius 
                         && sp != lastSpawnPoint 
                         && !IsPointInView(sp.position))
            .OrderBy(sp => Vector3.Distance(player.position, sp.position))
            .ToArray();

        Transform chosenPoint = null;
        if (validSpawnPoints.Length > 0)
        {
            chosenPoint = validSpawnPoints.First();
        }
        else
        {
            // If none are valid (maybe player is in a corner?), pick something anyway
            chosenPoint = spawnPoints
                .Where(sp => Vector3.Distance(player.position, sp.position) > spawnRadius && sp != lastSpawnPoint)
                .OrderBy(sp => Vector3.Distance(player.position, sp.position))
                .FirstOrDefault();
        }

        if (chosenPoint == null)
        {
            // fallback
            chosenPoint = spawnPoints.OrderBy(sp => Vector3.Distance(player.position, sp.position)).First();
        }

        // 2) Actually spawn
        if (currentSlasher == null)
        {
            currentSlasher = Instantiate(slasherPrefab, chosenPoint.position, chosenPoint.rotation);
        }
        else
        {
            currentSlasher.transform.position = chosenPoint.position;
            currentSlasher.transform.rotation = chosenPoint.rotation;
            var agent = currentSlasher.GetComponent<NavMeshAgent>();
            if (agent != null && agent.isOnNavMesh)
            {
                agent.Warp(chosenPoint.position);
            }
        }
        currentSlasher.SetActive(true);
        lastSpawnPoint = chosenPoint;

        // Re-init AI
        var slasherAI = currentSlasher.GetComponent<HashSlingingSlasherAI>();
        if (slasherAI != null)
        {
            slasherAI.InitializeComponents();
            slasherAI.ResetBehavior();
        }

        // Inform scary event manager if you need
        if (scaryEvent != null)
        {
            scaryEvent.InitializeSlasher(currentSlasher, this);
        }

        // Play spawn SFX if desired
        PlaySpawnSFX(chosenPoint);

        // Kick off a routine to despawn after a random presence time
        StartCoroutine(DespawnSlasherAfterDelay());
    }

    private IEnumerator DespawnSlasherAfterDelay()
    {
        // If forced override, skip
        if (overrideSpawnDespawn)
        {
            yield break;
        }

        // Wait random presence time
        float presenceTime = Random.Range(minSlasherPresenceTime, maxSlasherPresenceTime);
        Debug.Log($"[SlasherManager] Presence time: {presenceTime} seconds");
        yield return new WaitForSeconds(presenceTime);

        // Poof effect
        PlayPoofParticle(currentSlasher.transform.position);

        // Deactivate
        currentSlasher.SetActive(false);

        // Wait random cooldown
        float spawnCooldown = Random.Range(minSpawnCooldown, maxSpawnCooldown);
        Debug.Log($"[SlasherManager] Spawn cooldown: {spawnCooldown} seconds");
        yield return new WaitForSeconds(spawnCooldown);

        // If not forced in the meantime, spawn again
        if (!overrideSpawnDespawn)
        {
            MoveSlasherToClosestSpawnPoint();
        }
    }

    // Add this near the bottom of SlasherManager
    public void DespawnSlasherAfterChase(float chaseDuration = 30f)
    {
        // Start a coroutine that waits for a set duration (or until chase finishes),
        // then despawns.
        StartCoroutine(CoDespawnSlasherAfterChase(chaseDuration));
    }

    private IEnumerator CoDespawnSlasherAfterChase(float chaseDuration)
    {
        Debug.Log($"[SlasherManager] Slasher is chasing (event interrupted). Will despawn after {chaseDuration} seconds...");
        yield return new WaitForSeconds(chaseDuration);

        // If the slasher is still active, forcibly despawn it.
        if (currentSlasher != null && currentSlasher.activeSelf)
        {
            Debug.Log("[SlasherManager] Chase duration ended. Despawning slasher now.");
            // Optionally play the poof effect:
            PlayPoofParticle(currentSlasher.transform.position);
            currentSlasher.SetActive(false);

            // If we want normal random spawns to continue after,
            // we can call the random cycle again:
            // StartCoroutine(DespawnSlasherAfterDelay()); 
            // or MoveSlasherToClosestSpawnPoint() etc., if desired.
        }
    }


    // =============================
    //        HELPER METHODS
    // =============================
    private bool IsPointInView(Vector3 point)
    {
        if (mainCamera == null) return false;

        Vector3 viewportPoint = mainCamera.WorldToViewportPoint(point);
        return (viewportPoint.x >= 0 && viewportPoint.x <= 1 
             && viewportPoint.y >= 0 && viewportPoint.y <= 1 
             && viewportPoint.z > 0);
    }

    private void PlaySpawnSFX(Transform spawnPoint)
    {
        if (currentSlasher == null) return;
        var audioSource = currentSlasher.GetComponent<AudioSource>();
        if (audioSource == null) return;

        // Check the dictionary for a matching spawn name
        foreach (var kvp in spawnPointSFXMap)
        {
            if (spawnPoint.name.Contains(kvp.Key))
            {
                AudioManager.Instance.PlaySFXFromSource(kvp.Value, audioSource, 1f);
                break;
            }
        }
    }

    public void PlayPoofParticle(Vector3 position)
    {
        if (poofParticlePrefab == null) return;

        Vector3 poofPosition = position + new Vector3(0, 2f, 0);
        GameObject poofInstance = Instantiate(poofParticlePrefab, poofPosition, Quaternion.identity);

        ParticleSystem ps = poofInstance.GetComponent<ParticleSystem>();
        if (ps != null)
        {
            float duration = ps.main.duration + ps.main.startLifetime.constantMax;
            Destroy(poofInstance, duration + 0.5f);
        }
        else
        {
            Destroy(poofInstance, 1f);
        }
    }

    // Called by JumpscareHandler or AI to freeze spawns
    public void OnJumpscareStart()
    {
        isJumpscareActive = true;
    }
    public void OnJumpscareEnd()
    {
        isJumpscareActive = false;
    }

    /// <summary>
    /// Called by ScaryEventManager once an event ends. We do a random cooldown, etc.
    /// If you prefer that random logic does not start right away, you can do it here.
    /// </summary>
    public void OnScaryEventEnd()
    {
        // For example:
        // StartCoroutine(SpawnSlasherAfterCooldown(...));
        // Or do nothing if you want the normal cycle to continue
    }

    private void StopCurrentArrivalCheck() { /* Optional stub if needed */ }

           /// <summary>
    /// This is the **exact method** your EscapeManager / EndQuestManager
    /// are probably calling to despawn the current slasher immediately.
    /// </summary>
    public void DespawnCurrentSlasher()
    {
        // 1) Stop any coroutines the manager was running
        StopAllCoroutines();

        // 2) Also stop any coroutines on the Slasher AI itself
        if (currentSlasher != null)
        {
            var slasherAI = currentSlasher.GetComponent<HashSlingingSlasherAI>();
            if (slasherAI != null)
            {
                slasherAI.StopAllCoroutines();
            }
        }

        // 3) Deactivate the Slasher so it’s fully “gone” from the scene
        if (currentSlasher != null)
        {
            currentSlasher.SetActive(false);
        }

        Debug.Log("[SlasherManager] DespawnCurrentSlasher: Stopped coroutines & deactivated Slasher.");
    }


    /// <summary>
    /// This is the **exact method** your EscapeManager / EndQuestManager
    /// are probably calling to spawn the slasher near an escape point.
    /// </summary>
    public void SpawnSlasherForEscape(Transform spawnPoint)
    {
        // Stop any ongoing spawn/despawn coroutines
        StopAllCoroutines();

        if (currentSlasher == null)
        {
            currentSlasher = Instantiate(slasherPrefab, spawnPoint.position, spawnPoint.rotation);
        }
        else
        {
            currentSlasher.transform.position = spawnPoint.position;
            currentSlasher.transform.rotation = spawnPoint.rotation;
            var agent = currentSlasher.GetComponent<NavMeshAgent>();
            if (agent != null && agent.isOnNavMesh)
                agent.Warp(spawnPoint.position);
        }

        currentSlasher.SetActive(true);

        // Make the slasher chase immediately
        var slasherAI = currentSlasher.GetComponent<HashSlingingSlasherAI>();
        if (slasherAI != null)
        {
            slasherAI.InitializeComponents();
            slasherAI.ResetBehavior();
            slasherAI.StartChasingPlayer();

            // Optionally push chase behavior into “high lose-sight range”
            var chaseBehavior = slasherAI.GetComponent<ChaseBehavior>();
            if (chaseBehavior != null)
                chaseBehavior.SetHighLoseSightRange();
        }

        scaryEvent.InitializeSlasher(currentSlasher, this);
        PlaySpawnSFX(spawnPoint);
    }
}
