using EvolveGames;
using UnityEngine;
using EZCameraShake; // Ensure you have EZ Camera Shake plugin imported
using UnityEngine.Rendering.PostProcessing; // Ensure you have the Post-Processing stack imported;
using System.Collections;

public class JumpscareHandler : MonoBehaviour
{
    private Camera mainCamera; // Reference to the main camera
    private Camera jumpscareCamera; // Reference to the jumpscare camera
    private GameObject player; // Reference to the player object
    private GameObject spongebobModel; // Reference to the player model (SpongebobModel)
    public GameObject modelMesh; // Reference to the model's mesh to deactivate
    private PlayerController playerController; // Reference to the PlayerController script
    public Collider aiCollider; // Reference to the AI's collider
    private GameObject playerHUD; // Reference to the player's HUD
    private CameraShakeInstance shakeInstance; // Reference to the continuous shake instance
    private PostProcessVolume postProcessVolume; // Reference to the Post-Processing Volume
    private MotionBlur motionBlur;
    private GameObject jumpscareSlasher; // Reference to the JumpscareSlasher
    public Vector3 jumpscareSlasherOffset; // Offset for positioning the JumpscareSlasher
    public Vector3 slasherSpawnOffset = new Vector3(0, 5, -3f);
    public Vector3 slasherSpawnRotation = new Vector3(-13f, 160.065f, 0);
    public float yOffset = -2.0f; // Y-offset to keep slasher at the same height relative to player

    private DoorInteractionAI doorInteractionAI; // Reference to the DoorInteractionAI script
    private SlasherManager slasherManager;
    private GameManager gameManager;

    private bool isJumpscareActive = false;
    public CameraShaker jumpscareCameraShaker;

    void Start()
    {
        InitializeReferences();
    }

    private void InitializeReferences()
    {
        // Find the player by tag
        player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogError("Player not found. Make sure the player has the 'Player' tag.");
            return;
        }
        playerController = player.GetComponent<PlayerController>();
        if (playerController == null)
        {
            Debug.LogError("PlayerController script not found on the player object.");
        }

        // Find the SpongebobModel as a child of the player object
        spongebobModel = player.transform.Find("SpongebobModel")?.gameObject;
        if (spongebobModel == null)
        {
            Debug.LogError("SpongebobModel not found as a child of the player object.");
        }

        // Find the main camera by tag
        mainCamera = GameObject.FindGameObjectWithTag("Main").GetComponent<Camera>();
        if (mainCamera == null)
        {
            Debug.LogError("Main camera not found. Make sure the main camera has the 'MainCamera' tag.");
        }

        // Find the jumpscare camera by tag
        jumpscareCamera = GameObject.FindGameObjectWithTag("Jumpscare").GetComponent<Camera>();
        if (jumpscareCamera == null)
        {
            Debug.LogError("Jumpscare camera not found. Make sure the jumpscare camera has the 'JumpscareCamera' tag.");
        }
        else
        {
            // Set the jumpscare camera to inactive initially
            SetCameraAndChildrenActive(jumpscareCamera.gameObject, false);
        }

        // Assign the CameraShaker component for the jumpscare camera
        jumpscareCameraShaker = jumpscareCamera.GetComponent<CameraShaker>();
        if (jumpscareCameraShaker == null)
        {
            Debug.LogError("CameraShaker component not found on the jumpscare camera.");
        }


        // Find the player's HUD by tag
        playerHUD = GameObject.FindGameObjectWithTag("PlayerHUD");
        if (playerHUD == null)
        {
            Debug.Log("Player HUD not found. Make sure the HUD has the 'PlayerHUD' tag.");
        }

        // Find the JumpscareSlasher by tag
        jumpscareSlasher = GameObject.Find("JumpscareSlasher");
        if (jumpscareSlasher == null)
        {
            Debug.LogError("JumpscareSlasher not found. Make sure the JumpscareSlasher has the 'JumpscareSlasher' tag.");
        }
        else
        {
            // Set the JumpscareSlasher to inactive initially
            jumpscareSlasher.SetActive(false);
        }

        // Ensure the AI's collider is assigned
        if (aiCollider == null)
        {
            Debug.LogError("AI collider not assigned. Please assign the AI's collider in the inspector.");
        }

        // Find the Post-Processing Volume by tag
        GameObject ppObject = GameObject.FindGameObjectWithTag("PP");
        if (ppObject != null)
        {
            postProcessVolume = ppObject.GetComponent<PostProcessVolume>();
            if (postProcessVolume != null)
            {
                postProcessVolume.profile.TryGetSettings(out motionBlur);
                if (motionBlur == null)
                {
                    Debug.LogError("Motion Blur effect not found in the Post-Processing Volume.");
                }
                else
                {
                    motionBlur.enabled.value = false; // Disable motion blur at the start
                }
            }
            else
            {
                Debug.LogError("Post-Processing Volume component not found on the object with the 'PP' tag.");
            }
        }
        else
        {
            Debug.LogError("Post-Processing Volume object with the 'PP' tag not found.");
        }

        // Find the DoorInteractionAI script on the jumpscareSlasher
        doorInteractionAI = this.GetComponent<DoorInteractionAI>();
        if (doorInteractionAI == null)
        {
            Debug.LogError("DoorInteractionAI script not found on the JumpscareSlasher object.");
        }

        slasherManager = FindObjectOfType<SlasherManager>();
        if (slasherManager != null)
        {
            slasherManager.OnJumpscareEnd();
        }

        // Find the GameManager
        gameManager = FindObjectOfType<GameManager>();
        if (gameManager == null)
        {
            Debug.LogError("GameManager not found in the scene.");
        }
    }

    public void TriggerJumpscare(Vector3 aiPosition)
    {
        if (isJumpscareActive) return; // Ensure the jumpscare can only run once at a time
        isJumpscareActive = true;

        // Set gameover to true
        GameManager.gameover = true;

        if (slasherManager != null)
        {
            slasherManager.OnJumpscareStart();
        }

        // Hide the original slasher model and disable its AI
        if (aiCollider != null)
        {
            aiCollider.enabled = false;
        }
        if (modelMesh != null)
        {
            modelMesh.SetActive(false);
        }

        // Calculate the final rotation of the jumpscare camera
        Vector3 directionToAI = aiPosition - jumpscareCamera.transform.position;
        directionToAI.y = 0; // Ensure rotation only on the Y-axis
        Quaternion targetRotation = Quaternion.LookRotation(directionToAI);

        // Set the jumpscare slasher position and rotation based on the final camera orientation
        if (jumpscareSlasher != null)
        {
            Vector3 spawnPosition = jumpscareCamera.transform.position + targetRotation * Vector3.forward * Mathf.Abs(slasherSpawnOffset.z);
            spawnPosition.y = player.transform.position.y + yOffset; // Adjust the Y position dynamically

            jumpscareSlasher.transform.position = spawnPosition;

            // Ensure the JumpscareSlasher faces the camera
            jumpscareSlasher.transform.LookAt(jumpscareCamera.transform.position);
            Vector3 slasherRotation = jumpscareSlasher.transform.eulerAngles;
            slasherRotation.x = slasherSpawnRotation.x;
            slasherRotation.z = slasherSpawnRotation.z;
            jumpscareSlasher.transform.eulerAngles = slasherRotation;

            jumpscareSlasher.SetActive(true);

            AudioManager.Instance.StopAllAudio();
            AudioManager.Instance.StopMusic();

            // Play jumpscare sound effect
            AudioManager.Instance.PlaySFX("sfx_jumpscare", 1.0f);

            // Disable the DoorInteractionAI script
            if (doorInteractionAI != null)
            {
                doorInteractionAI.enabled = false;
            }

            if(playerController != null)
            {
                if(playerController.GetComponent<PlayerHide>().IsHidden)
                {
                    playerController.GetComponent<PlayerHide>().Hide(player.transform.position);
                }
            }
        }

        // Start the rotation coroutine
        StartCoroutine(RotateAndTrigger(aiPosition));
    }

    private IEnumerator RotateAndTrigger(Vector3 aiPosition)
    {
        // Position and rotate the jumpscare camera
        jumpscareCamera.transform.position = mainCamera.transform.position;
        jumpscareCamera.transform.rotation = mainCamera.transform.rotation;

        // Enable the jumpscare camera and disable the main camera
        mainCamera.gameObject.SetActive(false);
        SetCameraAndChildrenActive(jumpscareCamera.gameObject, true);

        // Enable motion blur
        if (motionBlur != null)
        {
            motionBlur.enabled.value = true;
        }

        // Disable player movement
        if (playerController != null)
        {
            playerController.DisableMovement();
        }

        // Disable the player's HUD
        if (playerHUD != null)
        {
            playerHUD.SetActive(false);
        }
        else
        {
            Debug.Log("Player HUD not assigned or not found.");
            playerHUD = GameObject.FindGameObjectWithTag("PlayerHUD");
            if(playerHUD != null)
            {
                playerHUD.SetActive(false);
            }

        }

        // Deactivate the player model (SpongebobModel)
        if (spongebobModel != null)
        {
            spongebobModel.SetActive(false);
        }
        else
        {
            Debug.LogError("SpongebobModel not assigned or not found.");
        }

        // Smoothly rotate the jumpscare camera to face the AI's last position on the Y-axis only
        Vector3 directionToAI = aiPosition - jumpscareCamera.transform.position;
        directionToAI.y = 0; // Ensure rotation only on the Y-axis
        Quaternion targetRotation = Quaternion.LookRotation(directionToAI);

        float rotationDuration = 0.2f;
        Quaternion initialRotation = jumpscareCamera.transform.rotation;
        float elapsedTime = 0f;

        // Zoom in the camera FOV
        float initialFOV = jumpscareCamera.fieldOfView;
        float targetFOV = 45f; // Adjust this value as needed
        while (elapsedTime < rotationDuration)
        {
            jumpscareCamera.transform.rotation = Quaternion.Lerp(initialRotation, targetRotation, elapsedTime / rotationDuration);
            jumpscareCamera.fieldOfView = Mathf.Lerp(initialFOV, targetFOV, elapsedTime / rotationDuration);
            elapsedTime += Time.deltaTime;
            yield return null;
        }
        jumpscareCamera.transform.rotation = targetRotation;
        jumpscareCamera.fieldOfView = targetFOV;

        // Disable motion blur after the rotation is complete
        if (motionBlur != null)
        {
            motionBlur.enabled.value = false;
        }

        // Trigger continuous camera shake after rotation is complete
        StartContinuousShake();

//        Debug.Log("Jumpscare triggered!");

        yield return new WaitForSeconds(1.2f); // Adjust the duration of the jumpscare as needed

        // Trigger the canvas fade in
        if (gameManager != null)
        {
            gameManager.TriggerCanvasFadeIn(true);
        }
    }

    private void StartContinuousShake()
    {
        // Ensure the jumpscareCameraShaker is assigned
        if (jumpscareCameraShaker != null)
        {
            // Start a continuous shake from the original position using the jumpscare camera shaker
            shakeInstance = jumpscareCameraShaker.StartShakeFromOriginalPosition(1f, 1f, 0.05f, new Vector3(0.15f, 0.15f, 0.15f), new Vector3(1, 1, 1));
        }
        else
        {
            Debug.LogError("jumpscareCameraShaker is not assigned.");
        }
    }

    public void StopContinuousShake()
    {
        // Stop the continuous shake
        if (shakeInstance != null)
        {
            shakeInstance.StartFadeOut(1f); // Fade out over 1 second, adjust as needed
        }
    }


    private void SetCameraAndChildrenActive(GameObject cameraObject, bool isActive)
    {
        Camera mainCameraComponent = cameraObject.GetComponent<Camera>();
        if (mainCameraComponent != null)
        {
            mainCameraComponent.enabled = isActive;
        }

        foreach (Camera childCamera in cameraObject.GetComponentsInChildren<Camera>())
        {
            childCamera.enabled = isActive;
        }
    }
}
