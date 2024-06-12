using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using System;

public class TaskInteraction : MonoBehaviour
{
    public float minHoldDuration = 2f; // Minimum hold duration
    public float maxHoldDuration = 5f; // Maximum hold duration
    public int minClicksToComplete = 5;
    public int maxClicksToComplete = 15;
    public float minTimeToDecrease = 0.2f;
    public float maxTimeToDecrease = 1.0f;
    public bool useRapidClickMode = false;

    public KeyCode interactKey = KeyCode.E;

    public Slider progressBar;
    public Image interactionImage;

    private float currentHoldTime = 0f;
    private float holdDuration; // Actual hold duration, randomized
    private int clicksToComplete;
    private float timeToDecrease;
    private int currentClicks = 0;
    private bool isInteracting = false;
    private float currentTime = 0f;
    private Transform playerCamera;
    private CanvasGroup canvasGroup;
    private Vector3 originalScale;
    private Vector3 expandedScale;
    private Action onComplete;

    private QuestManager questManager; // Reference to the QuestManager
    public string questDescription = "Task Description"; // Task description for the quest

    public Animator animator; // Reference to the Animator component

    public void InitializeTask()
    {
        questManager = FindObjectOfType<QuestManager>();

        if (progressBar != null)
        {
            progressBar.value = 0;
            canvasGroup = progressBar.GetComponentInParent<CanvasGroup>();
            canvasGroup.alpha = 0;
            canvasGroup.blocksRaycasts = false;
            originalScale = progressBar.transform.localScale;
            expandedScale = originalScale * 1.2f;
            progressBar.transform.localScale = Vector3.zero;
        }

        holdDuration = UnityEngine.Random.Range(minHoldDuration, maxHoldDuration);
        clicksToComplete = UnityEngine.Random.Range(minClicksToComplete, maxClicksToComplete);
        timeToDecrease = UnityEngine.Random.Range(minTimeToDecrease, maxTimeToDecrease);

        if (useRapidClickMode && interactionImage != null)
        {
            StartPulsingInteractionImage();
        }
        else if (interactionImage != null)
        {
            DOTween.Kill(interactionImage.transform);
        }

        Debug.Log("Task Initialized with Hold Duration: " + holdDuration + ", Clicks to Complete: " + clicksToComplete);
    }

    void Update()
    {
        if (isInteracting)
        {
            if (playerCamera != null)
            {
                Vector3 direction = playerCamera.position - progressBar.transform.position;
                direction.y = 0;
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
        if (Input.GetKey(interactKey))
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
        if (Input.GetKeyDown(interactKey))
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
            Debug.Log("Player entered interaction range.");
            if (canvasGroup != null)
            {
                // Reset scale and kill existing tweens
                progressBar.transform.DOKill();
                progressBar.transform.localScale = Vector3.zero; // Reset to zero scale

                canvasGroup.blocksRaycasts = true;
                canvasGroup.alpha = 1;
                progressBar.transform.DOScale(expandedScale, 0.3f).SetEase(Ease.OutBack).OnComplete(() =>
                {
                    progressBar.transform.DOScale(originalScale, 0.3f).SetEase(Ease.OutBack);
                    Debug.Log("Radial canvas animation completed.");
                });
                Debug.Log("Starting radial canvas animation.");
            }
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isInteracting = false;
            Debug.Log("Player exited interaction range.");
            if (canvasGroup != null)
            {
                progressBar.transform.DOKill();
                progressBar.transform.DOScale(expandedScale, 0.3f).SetEase(Ease.InBack).OnComplete(() =>
                {
                    progressBar.transform.DOScale(Vector3.zero, 0.3f).SetEase(Ease.InBack).OnComplete(() =>
                    {
                        canvasGroup.alpha = 0;
                        canvasGroup.blocksRaycasts = false;
                        Debug.Log("Radial canvas hidden.");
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
        canvasGroup.blocksRaycasts = false;

        progressBar.DOValue(1f, 0.3f).SetEase(Ease.OutCubic);
        progressBar.transform.DOScale(Vector3.zero, 0.4f).SetEase(Ease.InBack).OnComplete(() =>
        {
            progressBar.gameObject.SetActive(false);
            onComplete?.Invoke();

            if (interactionImage != null)
            {
                DOTween.Kill(interactionImage.transform);
            }

            if (questManager != null)
            {
                questManager.IncrementQuestCount(questDescription);
            }

            if (animator != null)
            {
                animator.SetTrigger("Complete");
            }

            Debug.Log("Task completed.");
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
