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

    private Animator fishAnimator;              // Reference to the Animator component on the fish
    private bool jumpscareTriggered = false;    // Ensures jumpscare is triggered only once per activation

    private Collider fishCollider;              // Reference to the Collider on the fish
    private ChocolateFishNavigator fishNavigator; // Reference to the ChocolateFishNavigator component

    private CameraShakeInstance shakeInstance;   // Instance of the ongoing camera shake

    public AudioSource audioSource;              // Reference to the AudioSource for playing audio clips

    /// <summary>
    /// Start is called before the first frame update.
    /// Initializes references and ensures initial states.
    /// </summary>
    void Start()
    {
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

            AudioManager.Instance.PlaySFX("sfx_chocolate", .7f);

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

        // Start navigation by calling ChocolateFishNavigator's StartNavigation
        if (fishNavigator != null)
        {
            fishNavigator.StartNavigation();
            audioSource.volume = 1.0f;
            AudioManager.Instance.PlaySFXFromSource("sfx_chocolaterun", audioSource, .5f);
            Debug.Log("ChocolateFishNavigator StartNavigation() called.");
        }
        else
        {
            Debug.LogError("ChocolateFishNavigator component is not set.");
        }

        // The ChocolateFishNavigator script will handle deactivation upon reaching the end point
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
        if (jumpscareTriggered) return; // Prevent multiple triggers

        if (other.CompareTag(playerTag))
        {
            // Check if the "Trash" quest count is exactly 1
            if (questManager != null)
            {
                int trashQuestCount = questManager.GetQuestCount("Trash");
                Debug.Log($"Player is within trigger. Current 'Trash' Quest Count: {trashQuestCount}");

                if (trashQuestCount == 1)
                {
                    Debug.Log("Conditions met. Triggering jumpscare.");
                    TriggerJumpscare();
                    // jumpscareTriggered is set in TriggerJumpscare
                }
            }
            else
            {
                Debug.LogError("QuestManager reference is not set in ChocolateManager.");
            }
        }
    }

    /// <summary>
    /// Detects key presses for debugging purposes.
    /// </summary>
    private void Update()
    {
        // Debug: Press 'J' to trigger the jumpscare
        if (Input.GetKeyDown(KeyCode.J))
        {
            Debug.Log("J key pressed. Triggering jumpscare.");
            TriggerJumpscare();
        }
    }
}
