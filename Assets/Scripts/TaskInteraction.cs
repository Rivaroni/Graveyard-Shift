using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using System;

public class TaskInteraction : MonoBehaviour
{
    public float holdDuration = 3f; // Duration required to hold the button to complete the task
    public int minClicksToComplete = 5; // Minimum clicks required for rapid click mode
    public int maxClicksToComplete = 15; // Maximum clicks required for rapid click mode
    public float minTimeToDecrease = 0.3f; // Minimum time interval to decrease clicks
    public float maxTimeToDecrease = 1.0f; // Maximum time interval to decrease clicks
    public bool useRapidClickMode = false; // Toggle between hold mode and rapid click mode

    public Slider progressBar;
    public Image interactionImage; // Reference to the E image for visual feedback

    private float currentHoldTime = 0f;
    private int clicksToComplete;
    private float timeToDecrease;
    private int currentClicks = 0;
    private bool isInteracting = false;
    private float currentTime = 0f;
    private Transform playerCamera;
    private CanvasGroup canvasGroup;
    private Vector3 originalScale;
    private Vector3 expandedScale;
    private Action onComplete; // Action to be invoked on task completion

    void Start()
    {
        if (progressBar != null)
        {
            progressBar.value = 0;
            canvasGroup = progressBar.GetComponentInParent<CanvasGroup>();
            canvasGroup.alpha = 0; // Hide initially
            canvasGroup.blocksRaycasts = false; // Ensure it doesn't interact when invisible
            originalScale = progressBar.transform.localScale;
            expandedScale = originalScale * 1.2f; // Slightly larger scale for the pop effect
            progressBar.transform.localScale = Vector3.zero; // Start from zero scale
        }

        // Randomize clicks and time for rapid click mode
        clicksToComplete = UnityEngine.Random.Range(minClicksToComplete, maxClicksToComplete);
        timeToDecrease = UnityEngine.Random.Range(minTimeToDecrease, maxTimeToDecrease);

        // Start the pulsing animation for the interaction image
        if (interactionImage != null)
        {
            StartPulsingInteractionImage();
        }
    }

    void Update()
    {
        if (isInteracting)
        {
            if (playerCamera != null)
            {
                Vector3 direction = playerCamera.position - progressBar.transform.position;
                direction.y = 0; // Keep only the horizontal direction
                progressBar.transform.rotation = Quaternion.LookRotation(-direction);
            }

            if (useRapidClickMode)
            {
                HandleRapidClickMode();
            }
            else
            {
                HandleHoldMode();
            }
        }
    }

    void HandleHoldMode()
    {
        if (Input.GetKey(KeyCode.E))
        {
            currentHoldTime += Time.deltaTime;
            UpdateProgressBar(currentHoldTime / holdDuration);

            if (currentHoldTime >= holdDuration)
            {
                CompleteTask();
            }
        }
        else
        {
            currentHoldTime = 0;
            UpdateProgressBar(currentHoldTime / holdDuration);
        }
    }

    void HandleRapidClickMode()
    {
        if (Input.GetKeyDown(KeyCode.E))
        {
            currentClicks++;
            UpdateProgressBar((float)currentClicks / clicksToComplete);

            if (currentClicks >= clicksToComplete)
            {
                CompleteTask();
            }
        }

        currentTime += Time.deltaTime;
        if (currentTime >= timeToDecrease)
        {
            currentTime = 0f;
            currentClicks = Mathf.Max(0, currentClicks - 1);
            UpdateProgressBar((float)currentClicks / clicksToComplete);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerCamera = other.GetComponentInChildren<Camera>().transform;
            isInteracting = true;
            if (canvasGroup != null)
            {
                canvasGroup.blocksRaycasts = true; // Enable interaction
                canvasGroup.alpha = 1; // Ensure it's visible before scaling
                progressBar.transform.DOScale(expandedScale, 0.3f).SetEase(Ease.OutBack).OnComplete(() =>
                {
                    progressBar.transform.DOScale(originalScale, 0.3f).SetEase(Ease.OutBack); // Scale back to original size
                });
            }
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isInteracting = false;
            if (canvasGroup != null)
            {
                progressBar.transform.DOScale(expandedScale, 0.3f).SetEase(Ease.InBack).OnComplete(() =>
                {
                    progressBar.transform.DOScale(Vector3.zero, 0.3f).SetEase(Ease.InBack).OnComplete(() =>
                    {
                        canvasGroup.alpha = 0; // Hide the progress bar
                        canvasGroup.blocksRaycasts = false; // Disable interaction
                    });
                });
            }
        }
    }

    void UpdateProgressBar(float progress)
    {
        if (progressBar != null)
        {
            progressBar.DOValue(progress, 0.1f).SetEase(Ease.OutCubic);
        }
    }

    void CompleteTask()
    {
        isInteracting = false;
        canvasGroup.blocksRaycasts = false; // Disable interaction

        progressBar.DOValue(1f, 0.3f).SetEase(Ease.OutCubic);
        progressBar.transform.DOScale(Vector3.zero, 0.4f).SetEase(Ease.InBack).OnComplete(() =>
        {
            progressBar.gameObject.SetActive(false); // Disable the radial progress bar to prevent further access

            onComplete?.Invoke(); // Invoke the completion action

            // Stop pulsing animation for the interaction image
            if (interactionImage != null)
            {
                DOTween.Kill(interactionImage.transform);
            }
        });
    }

    void StartPulsingInteractionImage()
    {
        interactionImage.transform.DOScale(0.98f, 0.3f).SetEase(Ease.InOutQuad).SetLoops(-1, LoopType.Yoyo);
    }

    public void SetOnCompleteAction(Action onCompleteAction)
    {
        onComplete = onCompleteAction;
    }
}
