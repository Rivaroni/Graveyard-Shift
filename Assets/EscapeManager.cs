using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class EscapeManager : MonoBehaviour
{
    public string escapeText = "Escape";
    public Sprite eSprite; // Sprite for E interactions
    public AudioSource audioSource; // Reference to the AudioSource component

    private bool playerInTrigger = false;
    private GameManager gameManager;

    private void Start()
    {
        gameManager = FindObjectOfType<GameManager>();
        if (gameManager == null)
        {
            Debug.LogError("GameManager not found in the scene.");
        }

        if (audioSource == null)
        {
            Debug.LogError("AudioSource not assigned in the inspector.");
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInTrigger = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInTrigger = false;
        }
    }

    public void Interact()
    {
        if (playerInTrigger)
        {
            Debug.Log("Player has escaped! Load cutscene here.");
            AudioManager.Instance.StopMusic();
            // Trigger the canvas fade in
            if (gameManager != null)
            {
                gameManager.TriggerCanvasFadeIn();
            }
            // Play escape sound effect
            PlayEscapeSFX();
            // Load the cutscene or end the game here.
            // For now, we just log a message.
        }
    }

    public string GetInteractText()
    {
        return escapeText;
    }

    private void PlayEscapeSFX()
    {
        if (audioSource != null)
        {
            AudioManager.Instance.PlaySFXFromSource("sfx_escape", audioSource);
        }
    }
}
