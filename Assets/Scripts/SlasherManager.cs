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
    EndGame,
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

    [Header("Spawn/Despawn Settings")]
    public float baseMinSpawnCooldown = 20f;   // Base spawn cooldown
    public float baseMaxSpawnCooldown = 60f;   // Base spawn cooldown

    [Range(0f, 0.5f)]
    public float spawnCooldownReductionFactor = 0.5f; // Reduce spawn cooldowns by up to 50%

    // At the class level, add:
    private List<Transform> excludedSpawnPoints = new List<Transform>();


    // If you have SFX mapped to spawnPoints by name
    private Dictionary<string, string> spawnPointSFXMap = new Dictionary<string, string>
    {
        { "DiningSpawnPoint", "sfx_diningspawn" },
        { "GarbageSpawnPoint", "sfx_garbagespawn" },
        { "OfficeSpawnPoint", "sfx_officespawn" },
        { "KitchenSpawnPoint", "sfx_kitchenspawn" },
        { "BathroomSpawnPoint", "sfx_bathroomspawn" }
    };

    public AudioSource spawnAudioSource;

    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform;
        scaryEvent = FindObjectOfType<ScaryEventManager>();

        // Optionally: spawn the slasher object once, keep it around
        currentSlasher = Instantiate(slasherPrefab, spawnPoints[0].position, spawnPoints[0].rotation);
        scaryEvent.InitializeSlasher(currentSlasher, this);
        currentSlasher.SetActive(false);

        minSpawnCooldown = baseMinSpawnCooldown;
        maxSpawnCooldown = baseMaxSpawnCooldown;

        // Add the initial spawn point to the exclusion list
        excludedSpawnPoints.Add(spawnPoints[0]);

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
                Debug.Log("[SlasherManager] Enter NormalRandom => starting random spawn loop.");
                // Cancel forced despawn if any
                overrideSpawnDespawn = false;
                // Kick off the indefinite cycle
                StartNormalRandomLoop();
                break;

            case SlasherPhase.PowerOutage:
            {
                Debug.Log("[SlasherManager] Entering PowerOutage phase. Despawning any current slasher, then forced random spawn.");

                // 1) Despawn if currently active
                DespawnCurrentSlasher();

                // 2) Wait just a moment for Despawn to finalize, then pick a random spawn
                StartCoroutine(SpawnSlasherPowerOutageRoutine());
                break;
            }
            case SlasherPhase.EndGame:
            DespawnCurrentSlasher();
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

         PlaySpawnSFX(spawnPoint);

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

    private Transform FindRandomValidSpawnPoint()
    {
        var validSpawnPoints = spawnPoints
            .Where(sp => Vector3.Distance(player.position, sp.position) > spawnRadius 
                        && sp != lastSpawnPoint 
                        && !excludedSpawnPoints.Contains(sp) // Use exclusion list
                        && !IsPointInView(sp.position))
            .ToArray();

        if (validSpawnPoints.Length == 0)
        {
            // Fallback: Any spawn point far from the player and not excluded
            validSpawnPoints = spawnPoints
                .Where(sp => Vector3.Distance(player.position, sp.position) > spawnRadius 
                            && !excludedSpawnPoints.Contains(sp)) // Use exclusion list
                .ToArray();
        }

        if (validSpawnPoints.Length == 0)
        {
            // No truly valid spawns => return null
            return null;
        }

        // Pick a random one
        int index = Random.Range(0, validSpawnPoints.Length);
        return validSpawnPoints[index];
    }



    private IEnumerator SpawnSlasherPowerOutageRoutine()
    {
        // Optional short wait, to ensure old Slasher is fully removed
        yield return new WaitForSeconds(0.2f);

        // 2a) Pick a random valid spawn
        Transform randomSpawnPoint = FindRandomValidSpawnPoint();
        if (randomSpawnPoint == null)
        {
            Debug.LogWarning("[SlasherManager] No valid spawn found for PowerOutage. Using fallback.");
            randomSpawnPoint = spawnPoints[0]; // fallback
        }

        // 2b) Force spawn the slasher so it never despawns
        overrideSpawnDespawn = true; // So no auto-despawn
        ForceSpawnAt(randomSpawnPoint, doNotDespawn:true);

        // 2c) Bump agent speed to 2.5
        if (currentSlasher != null)
        {
            var agent = currentSlasher.GetComponent<NavMeshAgent>();
            if (agent != null)
            {
                agent.speed = 2.5f;
                Debug.Log("[SlasherManager] Setting slasher agent speed to 2.5 for PowerOutage.");
            }
        }

        Debug.Log("[SlasherManager] PowerOutage Slasher forcibly spawned, indefinite presence.");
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
        if (spawnAudioSource == null) return;

        spawnAudioSource.gameObject.transform.position = spawnPoint.position;
        // Check the dictionary for a matching spawn name
        foreach (var kvp in spawnPointSFXMap)
        {
            if (spawnPoint.name.Contains(kvp.Key))
            {
                AudioManager.Instance.PlaySFXFromSource(kvp.Value, spawnAudioSource, 1f);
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
            PlayPoofParticle(currentSlasher.transform.position);
            currentSlasher.SetActive(false);
        }

        Debug.Log("[SlasherManager] DespawnCurrentSlasher: Stopped coroutines & deactivated Slasher.");
    }

    public void StartNormalRandomLoop()
    {
        // Stop any old coroutines so we don’t stack multiple loops
        StopAllCoroutines();
        StartCoroutine(CoNormalRandomLoop());
    }

    private IEnumerator CoNormalRandomLoop()
    {

            if (currentSlasher != null && currentSlasher.activeSelf)
            {
                Debug.Log("[SlasherManager] Slasher is active => despawn before new random spawn...");
                PlayPoofParticle(currentSlasher.transform.position);
                currentSlasher.SetActive(false);
            }

            // 1) Wait a random cooldown before spawning
            float spawnCooldown = Random.Range(minSpawnCooldown, maxSpawnCooldown);
            Debug.Log($"[SlasherManager] NormalRandom => waiting cooldown of {spawnCooldown} sec.");
            yield return new WaitForSeconds(spawnCooldown);


            // 3) Now do your normal spawn
            MoveSlasherToClosestSpawnPoint();
  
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
        PlayPoofParticle(currentSlasher.transform.position);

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

    public void MoveSlasherToPlayerPositionAndLook(float lookAroundTime = 3f, float travelTimeout = 15f)
    {
        // Stop any existing manager coroutines so we don't stack routines
        StopAllCoroutines();

        // Then run our dedicated routine
        StartCoroutine(CoMoveToPlayerAndLook(lookAroundTime, travelTimeout));
    }

    private IEnumerator CoMoveToPlayerAndLook(float lookAroundTime, float travelTimeout)
    {
        // 1) Ensure slasher is valid & active
        if (currentSlasher == null || !currentSlasher.activeSelf)
        {
            Debug.LogWarning("[SlasherManager] No active slasher to move!");
            yield break;
        }

        // 2) Grab NavMeshAgent & AI
        var agent = currentSlasher.GetComponent<NavMeshAgent>();
        var slasherAI = currentSlasher.GetComponent<HashSlingingSlasherAI>();
        if (agent == null || slasherAI == null)
        {
            Debug.LogWarning("[SlasherManager] Missing NavMeshAgent or AI script on slasher!");
            yield break;
        }

        if (!agent.isOnNavMesh)
        {
            Debug.LogWarning("[SlasherManager] Slasher agent is not on the NavMesh. Cannot move!");
            yield break;
        }

        // 3) Set destination to player's last known position
        Vector3 targetPos = player.position;
        Debug.Log($"[SlasherManager] Moving slasher to player's last known position at {targetPos}");
        agent.SetDestination(targetPos);

        // Optional: If you want to bump speed or ensure they're "walking"
        agent.speed = 4.5f; 
        slasherAI.SetAnimatorState("isWalking", true);

        // 4) Wait until arrival or a travel timeout
        float startTime = Time.time;
        while (Time.time - startTime < travelTimeout)
        {
            if (!agent.pathPending && agent.remainingDistance <= 1.0f)
            {
                Debug.Log("[SlasherManager] Slasher arrived near player's position, stopping to look around...");
                break;
            }
            yield return null;
        }

        // 5) Stop velocity => look around
        agent.velocity = Vector3.zero;
        agent.isStopped = true;

        // Make them look around
        slasherAI.SetAnimatorState("isWalking", false);
        slasherAI.SetAnimatorState("isLookingAround", true);

        // Wait the lookAroundTime
        yield return new WaitForSeconds(lookAroundTime);

        // 6) Done looking => resume searching
        slasherAI.SetAnimatorState("isLookingAround", false);
        agent.isStopped = false;

        // If your AI code has a "searching" or "idle" state, you can transition:
        slasherAI.TransitionToState(HashSlingingSlasherAI.AIState.Searching);

        Debug.Log("[SlasherManager] Done looking around. Resuming normal search.");
    }

       public void AdjustDifficulty(float progress)
        {
            // Ensure progress is between 0 and 1
            progress = Mathf.Clamp01(progress);

            // Adjust spawn cooldowns: reduce by spawnCooldownReductionFactor up to the set factor
            minSpawnCooldown = Mathf.Lerp(baseMinSpawnCooldown, baseMinSpawnCooldown * (1f - spawnCooldownReductionFactor), progress);
            maxSpawnCooldown = Mathf.Lerp(baseMaxSpawnCooldown, baseMaxSpawnCooldown * (1f - spawnCooldownReductionFactor), progress);

            Debug.Log($"[SlasherManager] Adjusted spawn cooldowns: {minSpawnCooldown} - {maxSpawnCooldown}");

        }

}
