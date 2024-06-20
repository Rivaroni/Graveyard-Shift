using EvolveGames;
using UnityEngine;
using DG.Tweening;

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
    public Transform aiTransform; // Reference to the AI's transform

    void Start()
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
            jumpscareCamera.gameObject.SetActive(false);
        }

        // Find the player's HUD by tag
        playerHUD = GameObject.FindGameObjectWithTag("PlayerHUD");
        if (playerHUD == null)
        {
            Debug.LogError("Player HUD not found. Make sure the HUD has the 'PlayerHUD' tag.");
        }

        // Ensure the AI's collider is assigned
        if (aiCollider == null)
        {
            Debug.LogError("AI collider not assigned. Please assign the AI's collider in the inspector.");
        }

        // Ensure the AI's transform is assigned
        if (aiTransform == null)
        {
            Debug.LogError("AI transform not assigned. Please assign the AI's transform in the inspector.");
        }
    }

    public void TriggerJumpscare()
    {
        // Deactivate the AI immediately
        if (aiCollider != null)
        {
            aiCollider.enabled = false;
        }
        if (modelMesh != null)
        {
            modelMesh.SetActive(false);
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
            Debug.LogError("Player HUD not assigned or not found.");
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

        // Position and rotate the jumpscare camera
        jumpscareCamera.transform.position = mainCamera.transform.position;
        jumpscareCamera.transform.rotation = mainCamera.transform.rotation;

        // Enable the jumpscare camera and disable the main camera
        mainCamera.gameObject.SetActive(false);
        jumpscareCamera.gameObject.SetActive(true);

        // Smoothly rotate the jumpscare camera to face the AI's position on the Y-axis only
        Vector3 directionToAI = new Vector3(aiTransform.position.x, jumpscareCamera.transform.position.y, aiTransform.position.z) - jumpscareCamera.transform.position;
        Quaternion targetRotation = Quaternion.LookRotation(directionToAI);
        jumpscareCamera.transform.DORotateQuaternion(targetRotation, 1f); // Adjust the duration as needed

        // Play jumpscare animation (assuming it's an Animator component on the jumpscare camera)
        Animator jumpscareAnimator = jumpscareCamera.GetComponent<Animator>();
        if (jumpscareAnimator != null)
        {
            // Uncomment this line if you have an animation to play
            // jumpscareAnimator.SetTrigger("PlayJumpscare");
        }

        Debug.Log("Jumpscare triggered!");
    }
}
