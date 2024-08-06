using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class EscapeManager : MonoBehaviour
{
    public string escapeText = "Escape";
    public Sprite eSprite; // Sprite for E interactions

    private bool playerInTrigger = false;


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
            // Load the cutscene or end the game here.
            // For now, we just log a message.
        }
    }

    public string GetInteractText()
    {
        return escapeText;
    }
}
