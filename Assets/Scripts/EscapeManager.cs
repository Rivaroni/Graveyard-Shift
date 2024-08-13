using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

public class EscapeManager : MonoBehaviour
{
    public string escapeText = "Escape";
    public Sprite eSprite; // Sprite for E interactions
    public AudioSource audioSource; // Reference to the AudioSource component

    private bool playerInTrigger = false;
    private bool hasPlayedEscapeSFX = false; // Flag to ensure the escape SFX is played only once
    private GameManager gameManager;
    public SlasherManager slasherManager;
    public GameTimer gameTimer;

    private void Start()
    {
        gameManager = FindObjectOfType<GameManager>();
        if (gameManager == null)
        {
            Debug.LogError("GameManager not found in the scene.");
        }

        gameTimer = FindObjectOfType<GameTimer>();
        if (gameTimer == null)
        {
            Debug.LogError("GameTimer not found in the scene.");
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
            slasherManager.DespawnCurrentSlasher();
            Debug.Log("Player has escaped! Load cutscene here.");
            AudioManager.Instance.StopMusic();
            // Trigger the canvas fade in
            if (gameManager != null)
            {
                gameManager.TriggerCanvasFadeIn(false);
            }
            // Play escape sound effect
            PlayEscapeSFX();
            gameTimer.StopTimerAndSave();
            StartCoroutine(LoadGameoverAfterDelay());
        }
    }

    public string GetInteractText()
    {
        return escapeText;
    }

    private void PlayEscapeSFX()
    {
        if (audioSource != null && !hasPlayedEscapeSFX)
        {
            AudioManager.Instance.PlaySFXFromSource("sfx_escape", audioSource);
            hasPlayedEscapeSFX = true; // Set the flag to true after playing the sound
        }
    }

    private IEnumerator LoadGameoverAfterDelay()
    {
        yield return new WaitForSeconds(3f);
        SceneManager.LoadScene("Gameover");
    }
}
