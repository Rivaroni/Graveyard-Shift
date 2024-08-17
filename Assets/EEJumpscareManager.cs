using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EEJumpscareManager : MonoBehaviour
{
    public GameObject nosferatuEE;
    public Camera mainCam;
    private Animator nosferatuAnim;
    private RectTransform nosferatuRectTransform;
    bool hasNosferatuSpawned = false;
    bool hasNosferatuBeenSeen = false;
    public DutchmanManager dutchmanManager; // Reference to the DutchmanManager
    private bool hasDutchmanBeenTriggered = false; // To ensure the Dutchman event is only triggered once

    private const string DutchmanTriggeredKey = "DutchmanTriggered"; // Key for storing in PlayerPrefs
    private bool hasTriggeredBefore = false; // Tracks if Dutchman has been triggered in any previous session

    // Start is called before the first frame update
    void Start()
    {
        nosferatuAnim = nosferatuEE.GetComponent<Animator>();
        nosferatuRectTransform = nosferatuEE.GetComponent<RectTransform>();
        hasNosferatuSpawned = false;

        // Check if Dutchman has ever been triggered before in any session
        hasTriggeredBefore = PlayerPrefs.GetInt(DutchmanTriggeredKey, 0) == 1;

        // Reset the flag for each game session
        hasDutchmanBeenTriggered = false;

        // Debug: Log whether the Dutchman has been triggered in previous sessions
        if (hasTriggeredBefore)
        {
            Debug.Log("Dutchman has been triggered in a previous session. Chance for this session is 20%.");
        }
        else
        {
            Debug.Log("Dutchman has never been triggered before. Chance for this session is 100%.");
        }
    }

    private void Update()
    {
        /* Debug: Reset PlayerPrefs if "Y" is pressed
        if (Input.GetKeyDown(KeyCode.Y))
        {
            ResetDutchmanTrigger();
        }*/

        if (hasNosferatuSpawned && !hasNosferatuBeenSeen)
        {
            if (IsRectTransformVisible(nosferatuRectTransform, mainCam))
            {
                TriggerNosferatuFadeOut();
            }
        }
    }

    public void SpawnNosferatu()
    {
        if (!hasNosferatuSpawned)
        {
            nosferatuEE.SetActive(true); // Ensure the UI element is active
            nosferatuAnim.enabled = true;
            hasNosferatuSpawned = true;
        }
    }

    public void TriggerNosferatuFadeOut()
    {
        if (hasNosferatuSpawned && !hasNosferatuBeenSeen)
        {
            nosferatuAnim.Play("NosferatuFadeOut");
            hasNosferatuBeenSeen = true;
        }
    }

    public void TriggerDutchman()
    {
        // Immediately set the flag to prevent multiple triggers
        if (!hasDutchmanBeenTriggered)
        {
            hasDutchmanBeenTriggered = true;

            // Determine the chance of triggering the Dutchman
            float triggerChance = hasTriggeredBefore ? 0.3f : 1f; // 20% chance if previously triggered, otherwise 100%

            // Debug: Log the chance calculation
            Debug.Log($"Dutchman trigger chance: {triggerChance * 100}%");

            if (dutchmanManager != null && !dutchmanManager.hasDutchmanEventOccurred)
            {
                if (Random.value <= triggerChance)
                {
                    Debug.Log("Dutchman Jumpscare triggered!");
                    dutchmanManager.StartCoroutine(dutchmanManager.ActivateDutchman());

                    // Store the fact that the Dutchman has been triggered in PlayerPrefs
                    PlayerPrefs.SetInt(DutchmanTriggeredKey, 1);
                    PlayerPrefs.Save(); // Ensure the PlayerPrefs are saved
                }
                else
                {
                    Debug.Log("Dutchman Jumpscare did not trigger this time.");
                }
            }
            else
            {
                Debug.LogError("DutchmanManager reference is missing or the event has already occurred.");
            }
        }
        else
        {
            Debug.LogWarning("Dutchman event has already been triggered.");
        }
    }


    private void ResetDutchmanTrigger()
    {
        PlayerPrefs.DeleteKey(DutchmanTriggeredKey);
        PlayerPrefs.Save();
        hasTriggeredBefore = false;
        hasDutchmanBeenTriggered = false;
        Debug.Log("Dutchman trigger has been reset in PlayerPrefs.");
    }

    private bool IsRectTransformVisible(RectTransform rectTransform, Camera camera)
    {
        Vector3[] corners = new Vector3[4];
        rectTransform.GetWorldCorners(corners);

        foreach (Vector3 corner in corners)
        {
            Vector3 viewportPoint = camera.WorldToViewportPoint(corner);
            if (viewportPoint.x >= 0 && viewportPoint.x <= 1 && viewportPoint.y >= 0 && viewportPoint.y <= 1 && viewportPoint.z > 0)
            {
                return true;
            }
        }
        return false;
    }
}
