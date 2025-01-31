using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using EZCameraShake; // Ensure you have the EZ Camera Shake plugin imported

public class ChocolateManager : MonoBehaviour
{
    [Header("Chocolate Fish Setup")]
    [Tooltip("Reference to the existing Chocolate Fish GameObject with Animator and NavMeshAgent.")]
    public GameObject chocolateFish;             // Reference to the Chocolate Fish GameObject with Animator and NavMeshAgent

    [Tooltip("Point where the fish runs off to.")]
    public Transform endPoint;                  // Destination point for the fish

    [Header("Jumpscare Settings")]
    [Tooltip("Delay before the YELL animation plays.")]
    public float yellDelay = 0.5f;              // Delay before YELL animation

    [Tooltip("Duration of the YELL animation.")]
    public float yellAnimationDuration = 1.0f;  // Duration of YELL animation

    [Header("Camera Shake Settings")]
    [Tooltip("Reference to the specific CameraShaker instance you want to use for the fish jumpscare.")]
    public CameraShaker targetCameraShaker;      // Assign via Inspector

    [Tooltip("Magnitude for the camera shake.")]
    public float shakeMagnitude = 10f;

    [Tooltip("Roughness for the camera shake.")]
    public float shakeRoughness = 20f;

    [Tooltip("Time to fade in the shake effect.")]
    public float shakeFadeInTime = 0.05f;

    [Tooltip("Time over which the shake fades out.")]
    public float shakeFadeOutTime = 0.1f;

    [Tooltip("Total duration of the camera shake before starting to fade out.")]
    public float shakeDuration = 2.0f;          // New field for total shake duration

    [Header("Trigger Settings")]
    [Tooltip("Tag assigned to the player.")]
    public string playerTag = "Player";         // Tag assigned to the player

    [Header("References")]
    [Tooltip("Reference to the QuestManager.")]
    public QuestManager questManager;           // Reference to the QuestManager

    [Header("Camera Settings")]
    [Tooltip("Reference to the main camera.")]
    public Camera mainCamera;                   // Reference to the main camera

    [Header("Chocolate Bar Settings")]
    [Tooltip("Reference to the Chocolate Bar GameObject on the fish's hand.")]
    public GameObject chocolateBarOnHand;       // Existing Chocolate Bar GameObject in the fish's hand

    [Tooltip("Chocolate Bar prefab to spawn when the fish starts running.")]
    public GameObject chocolateBarPrefab;       // Prefab to instantiate

    [Tooltip("Transform where the chocolate bar should be spawned.")]
    public Transform chocolateBarSpawnPoint;    // Spawn location for the prefab

    public AudioSource audioSource;              // Reference to the AudioSource for playing audio clips

    private Animator fishAnimator;              // Reference to the Animator component on the fish
    private bool jumpscareTriggered = false;    // Ensures jumpscare is triggered only once per activation

    private Collider fishCollider;              // Reference to the Collider on the fish
    private ChocolateFishNavigator fishNavigator; // Reference to the ChocolateFishNavigator component

    private CameraShakeInstance shakeInstance;   // Instance of the ongoing camera shake

    // Tracking if the player is within the trigger zone
    private bool isPlayerInTrigger = false;

    // Flag to track if the first playthrough has been completed
    private bool hasCompletedFirstJumpscare = false;

    // PlayerPrefs key
    private const string FirstJumpscareKey = "HasCompletedFirstJumpscare";

    private bool hasCheckedChance = false;


    void Start()
    {
        // Load the playthrough flag from PlayerPrefs
        hasCompletedFirstJumpscare = PlayerPrefs.GetInt(FirstJumpscareKey, 0) == 1;

        Debug.Log($"Has Completed First Jumpscare: {hasCompletedFirstJumpscare}");

        // Ensure the fish GameObject is initially inactive
        if (chocolateFish != null && chocolateFish.activeSelf)
        {
            chocolateFish.SetActive(false);
            Debug.Log("Chocolate Fish GameObject set to inactive.");
        }

        // Validate Chocolate Fish reference
        if (chocolateFish == null)
        {
            Debug.LogError("Chocolate Fish GameObject is not assigned in ChocolateManager.");
            return;
        }

        // Get references to Animator and ChocolateFishNavigator
        fishAnimator = chocolateFish.GetComponentInChildren<Animator>();
        if (fishAnimator == null)
        {
            Debug.LogError("Chocolate Fish GameObject is missing an Animator component in its children.");
        }
        else
        {
            Debug.Log("Animator component found on Chocolate Fish.");
        }

        fishNavigator = chocolateFish.GetComponent<ChocolateFishNavigator>();
        if (fishNavigator == null)
        {
            Debug.LogError("Chocolate Fish GameObject is missing a ChocolateFishNavigator component.");
        }
        else
        {
            Debug.Log("ChocolateFishNavigator component found on Chocolate Fish.");
            // Assign the endTransform to ChocolateFishNavigator
            if (endPoint != null)
            {
                fishNavigator.endTransform = endPoint;
                Debug.Log("End Point assigned to ChocolateFishNavigator.");
            }
            else
            {
                Debug.LogError("End Point is not assigned in ChocolateManager.");
            }
        }

        // Get the Collider component
        fishCollider = chocolateFish.GetComponentInChildren<Collider>();
        if (fishCollider == null)
        {
            Debug.LogError("Chocolate Fish GameObject is missing a Collider component in its children.");
        }
        else
        {
            Debug.Log("Collider component found on Chocolate Fish.");
        }

        // Assign mainCamera if not set
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
            if (mainCamera == null)
            {
                Debug.LogError("Main Camera not found.");
            }
            else
            {
                Debug.Log("Main Camera assigned via Camera.main.");
            }
        }
        else
        {
            Debug.Log("Main Camera assigned via Inspector.");
        }

        // Validate CameraShaker reference
        if (targetCameraShaker == null)
        {
            Debug.LogError("CameraShaker is not assigned in ChocolateManager. Please assign the CameraShaker instance.");
        }
        else
        {
            targetCameraShaker.enabled = false; // Disable initially to prevent unwanted shaking
            Debug.Log("CameraShaker disabled initially.");
        }

        // Validate Chocolate Bar references
        if (chocolateBarOnHand == null)
        {
            Debug.LogError("ChocolateBarOnHand is not assigned in ChocolateManager.");
        }
        else
        {
            Debug.Log("ChocolateBarOnHand is assigned.");
        }

        if (chocolateBarPrefab == null)
        {
            Debug.LogError("ChocolateBarPrefab is not assigned in ChocolateManager.");
        }
        else
        {
            Debug.Log("ChocolateBarPrefab is assigned.");
        }

        if (chocolateBarSpawnPoint == null)
        {
            // Optionally, set to a child transform named "SpawnPoint" if it exists
            Transform spawnPointTransform = chocolateBarOnHand.transform.Find("SpawnPoint");
            if (spawnPointTransform != null)
            {
                chocolateBarSpawnPoint = spawnPointTransform;
                Debug.Log("ChocolateBarSpawnPoint assigned to 'SpawnPoint' child transform.");
            }
            else
            {
                // Fallback to the hand's transform
                chocolateBarSpawnPoint = chocolateBarOnHand.transform;
                Debug.Log("ChocolateBarSpawnPoint set to ChocolateBarOnHand's transform.");
            }
        }
        else
        {
            Debug.Log("ChocolateBarSpawnPoint is assigned.");
        }

        // Subscribe to QuestManager's event if using events
        if (questManager != null)
        {
            questManager.OnQuestUpdated += HandleQuestUpdated;
        }
        else
        {
            Debug.LogError("QuestManager reference is not set in ChocolateManager.");
        }
    }

    void OnDestroy()
    {
        // Unsubscribe from QuestManager's event
        if (questManager != null)
        {
            questManager.OnQuestUpdated -= HandleQuestUpdated;
        }
    }

    /// <summary>
    /// Handles quest updates from QuestManager.
    /// </summary>
    /// <param name="description">Description of the quest.</param>
    /// <param name="currentCount">Current count of the quest.</param>
    private void HandleQuestUpdated(string description, int currentCount)
    {
        if (description == "Trash" && currentCount == 1)
        {
            Debug.Log("Received quest update: 'Trash' count is now 1.");
            // If the player is already in the trigger zone, trigger the jumpscare
            if (isPlayerInTrigger && !jumpscareTriggered)
            {
                Debug.Log("Player is in trigger zone and 'Trash' count is 1. Triggering jumpscare.");
                TriggerJumpscare();
            }
        }
    }

    /// <summary>
    /// Triggers the jumpscare sequence by enabling the chocolate fish and starting animations.
    /// </summary>
    public void TriggerJumpscare()
    {
        if (jumpscareTriggered)
        {
            Debug.LogWarning("Jumpscare is already in progress.");
            return;
        }

        // Check if it's the first playthrough or subsequent
        bool shouldTrigger = false;

        if (!hasCompletedFirstJumpscare)
        {
            // First playthrough: always trigger
            shouldTrigger = true;
            hasCompletedFirstJumpscare = true;

            // Save the flag to PlayerPrefs
            PlayerPrefs.SetInt(FirstJumpscareKey, 1);
            PlayerPrefs.Save();

            Debug.Log("First jumpscare triggered. Flag saved to PlayerPrefs.");
        }
        else
        {
            // Subsequent playthroughs: 20% chance
            float randomValue = Random.value; // Returns a float between 0.0 [inclusive] and 1.0 [inclusive]
            if (randomValue <= 0.2f)
            {
                shouldTrigger = true;
                Debug.Log($"Random chance for jumpscare: {randomValue} <= 0.2. Triggering jumpscare.");
            }
            else
            {
                Debug.Log($"Random chance for jumpscare: {randomValue} > 0.2. Skipping jumpscare.");
                hasCheckedChance = true; // Skip checking the chance again
            }
        }

        if (!shouldTrigger)
        {
            return; // Do not proceed with jumpscare
        }

        if (chocolateFish == null)
        {
            Debug.LogError("Chocolate Fish GameObject reference is not set.");
            return;
        }

        if (fishNavigator == null)
        {
            Debug.LogError("ChocolateFishNavigator component is not found on Chocolate Fish.");
            return;
        }

        // Ensure the fish is on the NavMesh
        NavMeshAgent fishAgent = chocolateFish.GetComponent<NavMeshAgent>();
        if (fishAgent != null)
        {
            Vector3 validSpawnPosition;
            if (NavMesh.SamplePosition(chocolateFish.transform.position, out NavMeshHit hit, 1.0f, NavMesh.AllAreas))
            {
                validSpawnPosition = hit.position;
                fishAgent.Warp(validSpawnPosition);
                Debug.Log($"Fish warped to valid NavMesh position: {validSpawnPosition}");
            }
            else
            {
                Debug.LogError("Cannot find a valid NavMesh position for the fish's spawn point.");
                return;
            }
        }
        else
        {
            Debug.LogError("NavMeshAgent component is missing on Chocolate Fish.");
            return;
        }

        // Enable the Chocolate Fish GameObject
        chocolateFish.SetActive(true);
        Debug.Log("Chocolate Fish activated.");

        // Reset the NavMeshAgent's path if necessary
        if (fishAgent != null)
        {
            fishAgent.ResetPath();
            Debug.Log("NavMeshAgent path reset.");
        }

        // Start the jumpscare coroutine
        StartCoroutine(JumpscareSequence());

        jumpscareTriggered = true; // Set the flag to prevent re-triggering
        Debug.Log("Jumpscare sequence started.");
    }

    /// <summary>
    /// Coroutine that manages the jumpscare sequence.
    /// Waits until the fish's collider is visible to the player's camera before playing YELL animation and triggering camera shake.
    /// </summary>
    private IEnumerator JumpscareSequence()
    {
        // Wait until the fish's collider is visible to the player's camera
        yield return StartCoroutine(WaitUntilVisible());

        // Wait for yellDelay before triggering YELL animation
        yield return new WaitForSeconds(yellDelay);
        Debug.Log("Yell delay elapsed.");

        // Play the YELL animation
        if (fishAnimator != null)
        {
            fishAnimator.SetTrigger("YELL"); // Ensure you have a trigger parameter named "YELL" in your Animator
            Debug.Log("YELL animation triggered.");

            audioSource.Stop();
            audioSource.loop = false;
            audioSource.volume = 1.0f;

            AudioManager.Instance.PlaySFX("sfx_chocolate", 0.8f);

            yield return new WaitForSeconds(0.3f);

            // Trigger camera shake when YELL animation starts
            TriggerCameraShake();
        }

        // Wait for the yell animation to finish
        yield return new WaitForSeconds(yellAnimationDuration);
        Debug.Log("YELL animation duration elapsed.");

        // Play the RUN animation
        if (fishAnimator != null)
        {
            fishAnimator.SetTrigger("RUN"); // Ensure you have a trigger parameter named "RUN" in your Animator
            Debug.Log("RUN animation triggered.");
        }

        // Spawn the chocolate bar prefab
        SpawnChocolateBar();

        // Start navigation by calling ChocolateFishNavigator's StartNavigation
        if (fishNavigator != null)
        {
            fishNavigator.StartNavigation();
            audioSource.volume = 1.0f;
            AudioManager.Instance.PlaySFXFromSource("sfx_chocolaterun", audioSource, 0.5f);
            Debug.Log("ChocolateFishNavigator StartNavigation() called.");
        }
        else
        {
            Debug.LogError("ChocolateFishNavigator component is not set.");
        }

        // The ChocolateFishNavigator script will handle deactivation upon reaching the end point
    }

    /// <summary>
    /// Spawns the chocolate bar prefab at the spawn point and handles the deactivation of the existing bar.
    /// </summary>
    private void SpawnChocolateBar()
    {
        if (chocolateBarOnHand != null)
        {
            chocolateBarOnHand.SetActive(false);
            Debug.Log("Existing Chocolate Bar on hand deactivated.");
        }
        else
        {
            Debug.LogWarning("ChocolateBarOnHand is not assigned. Skipping deactivation.");
        }

        if (chocolateBarPrefab != null && chocolateBarSpawnPoint != null)
        {
            GameObject spawnedBar = Instantiate(chocolateBarPrefab, chocolateBarSpawnPoint.position, chocolateBarSpawnPoint.rotation);
            Debug.Log($"Chocolate Bar prefab instantiated at {chocolateBarSpawnPoint.position}.");

            // Optional: Add force or any additional setup if needed
            Rigidbody rb = spawnedBar.GetComponent<Rigidbody>();
            if (rb != null)
            {
                // For example, apply a slight upward force to make it appear it was dropped
                rb.AddForce(Vector3.up * 2f, ForceMode.Impulse);
                Debug.Log("Applied upward force to the spawned Chocolate Bar.");
            }
            else
            {
                Debug.LogWarning("Spawned Chocolate Bar prefab does not have a Rigidbody component.");
            }
        }
        else
        {
            Debug.LogError("ChocolateBarPrefab or ChocolateBarSpawnPoint is not assigned in ChocolateManager.");
        }
    }

    /// <summary>
    /// Triggers the camera shake effect using the EZ Camera Shake plugin.
    /// </summary>
    private void TriggerCameraShake()
    {
        if (targetCameraShaker == null)
        {
            Debug.LogError("CameraShaker is not assigned. Cannot perform camera shake.");
            return;
        }

        // Enable the CameraShaker
        targetCameraShaker.enabled = true;

        // Start the camera shake
        shakeInstance = targetCameraShaker.StartShake(shakeMagnitude, shakeRoughness, shakeFadeInTime);
        Debug.Log("Camera shake started.");

        // Start coroutine to fade out the camera shake after the total shake duration
        StartCoroutine(FadeOutShakeAfterDelay(shakeDuration));
    }

    /// <summary>
    /// Coroutine to fade out the camera shake after a specified delay.
    /// </summary>
    /// <param name="delay">Time in seconds to wait before starting the fade out.</param>
    /// <returns>IEnumerator for coroutine.</returns>
    private IEnumerator FadeOutShakeAfterDelay(float delay)
    {
        // Wait for the total shake duration before starting fade out
        yield return new WaitForSeconds(delay);

        if (shakeInstance != null)
        {
            shakeInstance.StartFadeOut(shakeFadeOutTime);
            Debug.Log("Camera shake fade out started.");
        }

        // Wait for the fade-out duration
        yield return new WaitForSeconds(shakeFadeOutTime);

        // Disable the CameraShaker to prevent unwanted shaking
        if (targetCameraShaker != null)
        {
            targetCameraShaker.enabled = false;
            Debug.Log("CameraShaker disabled after fade out.");
        }
    }

    /// <summary>
    /// Coroutine that waits until the fish's collider is visible to the player's camera.
    /// </summary>
    private IEnumerator WaitUntilVisible()
    {
        if (fishCollider == null)
        {
            Debug.LogError("No Collider component found for visibility detection.");
            yield break;
        }

        if (mainCamera == null)
        {
            Debug.LogError("Main Camera not assigned in ChocolateManager.");
            yield break;
        }

        bool isVisible = false;

        while (!isVisible)
        {
            // Check if the collider is within the camera's view frustum
            if (IsColliderInView(fishCollider, mainCamera))
            {
                isVisible = true;
                Debug.Log("Chocolate Fish collider is now visible to the camera.");
                break;
            }
            else
            {
                // Optional: Reduce logging frequency to prevent console clutter
                // Debug.Log("Chocolate Fish collider is NOT visible.");
            }

            yield return null; // Wait for next frame
        }
    }

    /// <summary>
    /// Checks if the given collider is within the camera's view frustum.
    /// </summary>
    /// <param name="collider">The collider to check.</param>
    /// <param name="camera">The camera to check against.</param>
    /// <returns>True if the collider is visible, otherwise false.</returns>
    private bool IsColliderInView(Collider collider, Camera camera)
    {
        // Get the bounds of the collider
        Bounds bounds = collider.bounds;

        // Get the frustum planes of the camera
        Plane[] planes = GeometryUtility.CalculateFrustumPlanes(camera);

        // Check if the bounds intersect with the frustum
        bool isInView = GeometryUtility.TestPlanesAABB(planes, bounds);

        return isInView;
    }

    /// <summary>
    /// Detects if the player is within the trigger area and if the "Trash" quest count is 1.
    /// Triggers the jumpscare if both conditions are met.
    /// </summary>
    /// <param name="other">The Collider that stays within the trigger.</param>
    private void OnTriggerStay(Collider other)
    {
        if (jumpscareTriggered) return; 
        if (hasCheckedChance) return; 

        if (other.CompareTag(playerTag))
        {
            if (questManager != null)
            {
                int trashQuestCount = questManager.GetQuestCount("Trash");
                Debug.Log($"Player is within trigger. Current 'Trash' Quest Count: {trashQuestCount}");

                if (trashQuestCount == 1)
                {
                    // Mark that we've already rolled the chance
                    hasCheckedChance = true;

                    Debug.Log("Conditions met. Triggering jumpscare.");
                    TriggerJumpscare();
                }
            }
        }
    }


    /// <summary>
    /// Detects if the player enters the trigger area.
    /// </summary>
    private void OnTriggerEnter(Collider other)
    {
        if (hasCheckedChance) return; 
        
        if (other.CompareTag(playerTag))
        {
            isPlayerInTrigger = true;
            Debug.Log("Player entered the trigger zone.");

            // Check if the "Trash" quest count is already 1
            if (questManager != null)
            {
                int trashQuestCount = questManager.GetQuestCount("Trash");
                Debug.Log($"Current 'Trash' Quest Count: {trashQuestCount}");

                if (trashQuestCount == 1 && !jumpscareTriggered)
                {
                    Debug.Log("Player is in trigger zone and 'Trash' count is 1. Triggering jumpscare.");
                    TriggerJumpscare();
                }
            }
        }
    }

    /// <summary>
    /// Detects if the player exits the trigger area.
    /// </summary>
    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag(playerTag))
        {
            isPlayerInTrigger = false;
            Debug.Log("Player exited the trigger zone.");
        }
    }

}
