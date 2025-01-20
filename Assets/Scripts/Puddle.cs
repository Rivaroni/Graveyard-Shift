using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class Puddle : MonoBehaviour
{
    public int minClicksToClean = 5;
    public int maxClicksToClean = 15;
    public float minTimeToDecrease = 0.3f;
    public float maxTimeToDecrease = 1.0f;

    private int clicksToClean;
    private float timeToDecrease;
    private int currentClicks = 0;
    private bool isCleaning = false;
    private float currentTime = 0f;

    public Slider radialProgressBar;
    public Image eImage; // Reference to the E image
    private Transform playerCamera;
    private CanvasGroup canvasGroup;
    private Vector3 originalScale;
    private Vector3 expandedScale;

    private QuestManager questManager; // Reference to the QuestManager
    public string questDescription = "Mop Quest"; // Description of the quest
    private AudioSource audioSource;
//    float audioVolume = 1f;

    public ParticleSystem bubblePopParticle; // Reference to the bubble pop particle system

    void Start()
    {
        // Find QuestManager in the scene
        questManager = FindObjectOfType<QuestManager>();
        audioSource = GetComponent<AudioSource>();

        // Randomize clicks and time
        clicksToClean = Random.Range(minClicksToClean, maxClicksToClean);
        timeToDecrease = Random.Range(minTimeToDecrease, maxTimeToDecrease);

        if (radialProgressBar != null)
        {
            radialProgressBar.value = 0;
            canvasGroup = radialProgressBar.GetComponentInParent<CanvasGroup>();
            canvasGroup.alpha = 0; // Hide initially
            canvasGroup.blocksRaycasts = false; // Ensure it doesn't interact when invisible
            originalScale = radialProgressBar.transform.localScale;
            expandedScale = originalScale * 1.2f; // Slightly larger scale for the pop effect
            radialProgressBar.transform.localScale = Vector3.zero; // Start from zero scale
        }

        // Start the pulsing animation for the E image
        if (eImage != null)
        {
            StartPulsingEImage();
        }
    }

    void Update()
    {
        if(PauseManager.GameIsPaused)
        {
            return;
        }

        if (isCleaning)
        {
            // Make the progress bar face the camera without tilting down
            if (playerCamera != null)
            {
                Vector3 direction = playerCamera.position - radialProgressBar.transform.position;
                direction.y = 0; // Keep only the horizontal direction
                radialProgressBar.transform.rotation = Quaternion.LookRotation(-direction);
            }

            if (Input.GetMouseButtonDown(0))
            {
                if (audioSource != null && !audioSource.isPlaying)
                {
                    AudioManager.Instance.PlaySFXFromSource("sfx_mop", audioSource, 0.3f, 1f, true);
                }

                currentClicks++;
                UpdateProgressBar();

                if (currentClicks >= clicksToClean)
                {
                    CleanPuddle();
                }
            }

            currentTime += Time.deltaTime;
            if (currentTime >= timeToDecrease)
            {
                currentTime = 0f;
                currentClicks = Mathf.Max(0, currentClicks - 1);
                UpdateProgressBar();
            }
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerCamera = other.GetComponentInChildren<Camera>().transform;
            isCleaning = true;

            if (canvasGroup != null)
            {
                canvasGroup.blocksRaycasts = true; // Enable interaction
                canvasGroup.alpha = 1; // Ensure it's visible before scaling

                // Kill existing tweens and reset the progress bar
                radialProgressBar.transform.DOKill();
                radialProgressBar.transform.localScale = Vector3.zero; // Reset to zero scale

                radialProgressBar.transform.DOScale(expandedScale, 0.3f).SetEase(Ease.OutBack).OnComplete(() =>
                {
                    radialProgressBar.transform.DOScale(originalScale, 0.3f).SetEase(Ease.OutBack); // Scale back to original size
                });
            }
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isCleaning = false;
            ResetProgressBar();
            UpdateProgressBar();
            if (canvasGroup != null)
            {
                radialProgressBar.transform.DOKill();
                radialProgressBar.transform.DOScale(expandedScale, 0.3f).SetEase(Ease.InBack).OnComplete(() =>
                {
                    radialProgressBar.transform.DOScale(Vector3.zero, 0.3f).SetEase(Ease.InBack).OnComplete(() =>
                    {
                        canvasGroup.alpha = 0; // Hide the progress bar
                        canvasGroup.blocksRaycasts = false; // Disable interaction
                    });
                });
            }
        }
    }

    void ResetProgressBar()
    {
        if (radialProgressBar != null)
        {
            radialProgressBar.value = 0;
            currentClicks = 0;
            currentTime = 0f;
        }
    }

    void UpdateProgressBar()
    {
        if (radialProgressBar != null)
        {
            radialProgressBar.DOValue((float)currentClicks / clicksToClean, 0.5f).SetEase(Ease.OutCubic);

            if (currentClicks == 0 && audioSource != null && audioSource.isPlaying)
            {
                AudioManager.Instance.StopSFXLoop(audioSource);
            }
        }
    }

    void CleanPuddle()
    {
        // Prevent further interaction
        isCleaning = false;
        canvasGroup.blocksRaycasts = false; // Disable interaction

        if (audioSource != null && audioSource.isPlaying)
        {
            AudioManager.Instance.StopSFXLoop(audioSource);
        }

        // Animate the slider fill to stay full
        radialProgressBar.DOValue(1f, 0.3f).SetEase(Ease.OutCubic);

        AudioManager.Instance.PlaySFXFromSource("sfx_mopdone", audioSource, 0.3f);

        // Animate the slider to disappear
        radialProgressBar.transform.DOScale(Vector3.zero, 0.4f).SetEase(Ease.InBack).OnComplete(() =>
        {
            radialProgressBar.gameObject.SetActive(false); // Disable the radial progress bar to prevent further access

            // Play bubble pop particle system
            if (bubblePopParticle != null)
            {
//                Debug.Log("Attempting to play bubble pop effect");

                // Instantiate the particle system without a parent
                ParticleSystem popInstance = Instantiate(bubblePopParticle, radialProgressBar.transform.position, Quaternion.identity);

                if (popInstance != null)
                {
                //    Debug.Log("Bubble pop instance created successfully");
                //    Debug.Log("Bubble pop instance position: " + popInstance.transform.position);
                    popInstance.Play();
                //    Debug.Log("Bubble pop instance play called");

                    // Play the sound from the AudioSource on the particle system
                    AudioSource particleAudioSource = popInstance.GetComponent<AudioSource>();
                    if (particleAudioSource != null)
                    {
                        AudioManager.Instance.PlaySFXFromSourcePitch("sfx_bubblepop", particleAudioSource, 0.2f);
                       // Debug.Log("Bubble pop sound played");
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

            // Animate the GameObject to shrink and disappear
            transform.DOScale(Vector3.zero, 1.0f).SetEase(Ease.InBack).OnComplete(() =>
            {
                // Increment the quest count and update the UI
                if (questManager != null)
                {
                    questManager.IncrementQuestCount(questDescription);
                }

                // Kill all running tweens to avoid accessing destroyed objects
                DOTween.Kill(transform);
                DOTween.Kill(radialProgressBar.transform);

                // Stop pulsing animation for the E image
                if (eImage != null)
                {
                    DOTween.Kill(eImage.transform);
                }

                Destroy(gameObject); // Destroy the GameObject
            });
        });
    }

    void StartPulsingEImage()
    {
        eImage.transform.DOScale(0.98f, 0.3f).SetEase(Ease.InOutQuad).SetLoops(-1, LoopType.Yoyo);
    }
}
