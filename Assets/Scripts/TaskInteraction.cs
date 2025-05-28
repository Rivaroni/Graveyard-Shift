using System;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class TaskInteraction : MonoBehaviour
{
    public float minHoldDuration = 2f;
    public float maxHoldDuration = 5f;
    public int minClicksToComplete = 5;
    public int maxClicksToComplete = 15;
    public float minTimeToDecrease = 0.2f;
    public float maxTimeToDecrease = 1.0f;
    public bool useRapidClickMode = false;

    public KeyCode interactKey = KeyCode.E;

    public Slider progressBar;
    public Image interactionImage;
    public ParticleSystem bubblePopParticle; // Reference to the bubble pop particle system
    public GameObject progressBarObject;

    private float holdDuration;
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
    private Action onComplete;

    private QuestManager questManager;
    public string questDescription; // No default value needed
    public Animator animator;
    public string holdAudioClipName = null;
    public string doneAudioClipName = null;
    public AudioSource audioSource;
    private bool isAudioPlaying = false;
    public float holdAudioVolume = 0.4f;
    public float doneAudioVolume = 0.5f;

    public GameObject objectToDeactivate; // GameObject to deactivate once the task is completed

    public bool IsInteracting
    {
        get { return isInteracting; }
        private set { isInteracting = value; }
    }

    public event Action OnInteractionStart; // Event to notify interaction start

    private void Start()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if(progressBarObject != null)
        {
            if(questDescription != "End")
                progressBar.gameObject.SetActive(false);
        }
    }

    public void InitializeTask()
    {
        questManager = FindObjectOfType<QuestManager>();

        if(progressBarObject != null)
        {
            progressBar.gameObject.SetActive(true);
//            Debug.Log("Progress bar object is active");
        }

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
    }

    bool AreAllChildrenActive(GameObject parentObject)
    {
        if (parentObject == null) return false;

        foreach (Transform child in parentObject.transform)
        {
            if (!child.gameObject.activeInHierarchy)
            {
//                Debug.Log($"Child {child.name} is inactive.");
                return false;
            }
        }

        return true;
    }

    void Update()
    {
        if (isInteracting)
        {
            if (progressBarObject == null || !progressBarObject.activeInHierarchy || !AreAllChildrenActive(progressBarObject))
            {
//                Debug.Log("Progress bar, task canvas, or a child is inactive. Exiting interaction.");
                return;
            }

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
        if (Input.GetKeyDown(interactKey))
        {
            OnInteractionStart?.Invoke(); // Notify interaction start
            if (!isAudioPlaying)
            {
                if (!string.IsNullOrEmpty(holdAudioClipName) && audioSource != null)
                {
                    AudioManager.Instance.PlaySFXFromSource(holdAudioClipName, audioSource, holdAudioVolume, 1f, true);
                    isAudioPlaying = true;
                }
            }
        }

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

            if (!string.IsNullOrEmpty(holdAudioClipName) && audioSource != null && audioSource.isPlaying)
            {
                AudioManager.Instance.StopSFXLoop(audioSource);
                isAudioPlaying = false;
            }
        }
    }

    void HandleRapidClickMode()
    {
        if (Input.GetKeyDown(interactKey))
        {
            OnInteractionStart?.Invoke(); // Notify interaction start
            if (!isAudioPlaying)
            {
                if (!string.IsNullOrEmpty(holdAudioClipName) && audioSource != null)
                {
                    AudioManager.Instance.PlaySFXFromSource(holdAudioClipName, audioSource, holdAudioVolume, 1f, true);
                    isAudioPlaying = true;
                }
            }
        }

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

            if (currentClicks == 0 && audioSource != null && audioSource.isPlaying)
            {
                AudioManager.Instance.StopSFXLoop(audioSource);
                isAudioPlaying = false;
            }
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerCamera = other.GetComponentInChildren<Camera>().transform;
            IsInteracting = true;

            if (canvasGroup != null)
            {
                canvasGroup.blocksRaycasts = true;
                canvasGroup.alpha = 1;

                progressBar.transform.DOKill();
                progressBar.transform.localScale = Vector3.zero;

                progressBar.transform.DOScale(expandedScale, 0.3f).SetEase(Ease.OutBack).OnComplete(() =>
                {
                    progressBar.transform.DOScale(originalScale, 0.3f).SetEase(Ease.OutBack);
                });
            }
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            IsInteracting = false;
            currentHoldTime = 0f; // Reset hold time
            currentClicks = 0; // Reset clicks for rapid click mode
            UpdateProgressBar(0f);

            if (canvasGroup != null)
            {
                progressBar.transform.DOKill();
                progressBar.transform.DOScale(expandedScale, 0.3f).SetEase(Ease.InBack).OnComplete(() =>
                {
                    progressBar.transform.DOScale(Vector3.zero, 0.3f).SetEase(Ease.InBack).OnComplete(() =>
                    {
                        canvasGroup.alpha = 0;
                        canvasGroup.blocksRaycasts = false;
                    });
                });
            }
        }
    }

    void UpdateProgressBar(float progress)
    {
        if (progressBar != null)
        {
            progressBar.DOValue(progress, 0.5f).SetEase(Ease.OutCubic);

            if (progress == 0 && audioSource != null && audioSource.isPlaying)
            {
                AudioManager.Instance.StopSFXLoop(audioSource, false);
                isAudioPlaying = false;
            }
        }
    }

    void CompleteTask()
    {
        IsInteracting = false;
        canvasGroup.blocksRaycasts = false;

        if (!string.IsNullOrEmpty(holdAudioClipName) && audioSource != null && audioSource.isPlaying)
        {
            AudioManager.Instance.StopSFXLoop(audioSource);
            isAudioPlaying = false;
        }

        progressBar.DOValue(1f, 0.3f).SetEase(Ease.OutCubic);
        progressBar.transform.DOScale(Vector3.zero, 0.4f).SetEase(Ease.InBack).OnComplete(() =>
        {
            progressBar.gameObject.SetActive(false);
            onComplete?.Invoke();

            if (interactionImage != null)
            {
                DOTween.Kill(interactionImage.transform);
            }

            if (!string.IsNullOrEmpty(questDescription) && questManager != null)
            {
                questManager.IncrementQuestCount(questDescription);
            }

            if (animator != null)
            {
                animator.SetTrigger("Complete");
            }

            // Play bubble pop particle system
            if (bubblePopParticle != null)
            {
                Debug.Log("Attempting to play bubble pop effect");

                // Instantiate the particle system without a parent
                ParticleSystem popInstance = Instantiate(bubblePopParticle, progressBar.transform.position, Quaternion.identity);

                if (popInstance != null)
                {
      //              Debug.Log("Bubble pop instance created successfully");
//                    Debug.Log("Bubble pop instance position: " + popInstance.transform.position);
                    popInstance.Play();
        //            Debug.Log("Bubble pop instance play called");

                    // Play the sound from the AudioSource on the particle system
                    AudioSource particleAudioSource = popInstance.GetComponent<AudioSource>();
                    if (particleAudioSource != null)
                    {
                        AudioManager.Instance.PlaySFXFromSourcePitch("sfx_bubblepop", particleAudioSource, 0.2f);
                        Debug.Log("Bubble pop sound played");
                    }
                    else
                    {
                        Debug.Log("No AudioSource found on bubble pop particle system");
                    }
                }
                else
                {
                    Debug.Log("Failed to create bubble pop instance");
                }
                // Remove the Destroy for now to observe the particle system
                 Destroy(popInstance.gameObject, popInstance.main.duration + 1);
            }
            else
            {
                Debug.Log("Bubble pop particle reference is null");
            }

            if (!string.IsNullOrEmpty(doneAudioClipName) && audioSource != null)
            {
                AudioManager.Instance.PlaySFXOneShotFromSource(doneAudioClipName, audioSource, doneAudioVolume, 1f);
            }

            // Deactivate the optional GameObject if it's set
            if (objectToDeactivate != null)
            {
                objectToDeactivate.transform.DOScale(Vector3.zero, 1.0f).SetEase(Ease.InBack).OnComplete(() =>
                {
                    objectToDeactivate.SetActive(false);
                });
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
