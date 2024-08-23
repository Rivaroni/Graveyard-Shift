using UnityEngine;
using System.Collections;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    // Static variable to track if the game is over
    public static bool gameover = false;

    public PowerOutageEventManager powerOutageEventManager;
    public LightFlickeringManager lightFlickeringManager;
    public SlasherManager slasherManager;
    public QuestManager questManager; // Reference to the QuestManager
    public CanvasGroup canvasGroup; // Reference to the CanvasGroup you want to fade in

    public float minTimeBetweenEvents = 120f; // 2 minutes in seconds
    public float maxTimeBetweenEvents = 360f; // 6 minutes in seconds
    public int minEventCount = 1;
    public int maxEventCount = 3;
    public float fadeDuration = 0.5f; // Duration of the fade-in effect

    public int minRandomFlickerCount = 1;
    public int maxRandomFlickerCount = 3;
    public float minTimeBetweenRandomFlickers = 90f; // 1.5 minutes in seconds
    public float maxTimeBetweenRandomFlickers = 180f; // 3 minutes in seconds (you can adjust this as needed)

    private int currentEventCount = 0;
    private int targetEventCount;
    private int currentRandomFlickerCount = 0;
    private int targetRandomFlickerCount;
    private bool isEventRunning = false;
    private float timeToNextEvent;
    private float elapsedTime;

    private Coroutine manageEventsCoroutine;
    private Coroutine dimmingCoroutine;
    private Coroutine flickeringCoroutine;
    private Coroutine randomFlickerCoroutine;

    private void Start()
    {
        targetEventCount = Random.Range(minEventCount, maxEventCount + 1);
        targetRandomFlickerCount = Random.Range(minRandomFlickerCount, maxRandomFlickerCount + 1);
        manageEventsCoroutine = StartCoroutine(ManageEvents());
        randomFlickerCoroutine = StartCoroutine(ManageRandomFlickers());
        gameover = false;
    }

    private void Update()
    {
        // The code related to gameTimer.GetTimeRemaining() has been removed
        // Make sure to handle difficulty updates through another mechanism if necessary
    }

    private IEnumerator ManageEvents()
    {
        while (currentEventCount < targetEventCount)
        {
            timeToNextEvent = Random.Range(minTimeBetweenEvents, maxTimeBetweenEvents);
            elapsedTime = 0f;

            while (elapsedTime < timeToNextEvent)
            {
                elapsedTime += Time.deltaTime;

                if (!isEventRunning)
                {
                    float percentageElapsed = elapsedTime / timeToNextEvent;

                    if (percentageElapsed >= 0.5f && percentageElapsed < 0.5f + Time.deltaTime / timeToNextEvent)
                    {
                        StartOrRestartDimmingPhase();
                    }

                    if (percentageElapsed >= 0.75f && percentageElapsed < 0.75f + Time.deltaTime / timeToNextEvent)
                    {
                        StartOrRestartDimmingPhase();
                    }

                    if (percentageElapsed >= 1f)
                    {
                        StartOrRestartControlLightsBeforePowerOutage();
                        yield return new WaitUntil(() => !isEventRunning);
                    }
                }

                yield return null;
            }
        }
    }

    private void StartOrRestartDimmingPhase()
    {
        if (dimmingCoroutine != null)
        {
            StopCoroutine(dimmingCoroutine);
        }
        dimmingCoroutine = StartCoroutine(StartDimmingPhase());
    }

    private IEnumerator StartDimmingPhase()
    {
        Debug.Log("Starting dimming phase.");
        yield return lightFlickeringManager.StartDimmingPhase();
        dimmingCoroutine = null;
        Debug.Log("Dimming phase completed.");
    }

    private void StartOrRestartControlLightsBeforePowerOutage()
    {
        if (flickeringCoroutine != null)
        {
            StopCoroutine(flickeringCoroutine);
        }
        flickeringCoroutine = StartCoroutine(ControlLightsBeforePowerOutage());
    }

    private IEnumerator ControlLightsBeforePowerOutage()
    {
        isEventRunning = true;
        Debug.Log("Starting flickering phase.");

        // Start flickering lights
        yield return lightFlickeringManager.StartFlickeringPhase();

        Debug.Log("Flickering phase completed. Starting power outage event.");
        // Start the power outage event
        powerOutageEventManager.StartPowerOutageEvent();
    }

    private IEnumerator ManageRandomFlickers()
    {
        while (currentRandomFlickerCount < targetRandomFlickerCount)
        {
            float randomInterval = Random.Range(minTimeBetweenRandomFlickers, maxTimeBetweenRandomFlickers);

            yield return new WaitForSeconds(randomInterval);

            if (!isEventRunning)
            {
                StartCoroutine(PerformRandomFlicker());
                currentRandomFlickerCount++;
            }
        }
    }

    private IEnumerator PerformRandomFlicker()
    {
        Debug.Log("Performing random flicker.");
        yield return lightFlickeringManager.StartFlickeringPhase();
    }

    public void OnPowerOutageEventComplete()
    {
        currentEventCount++;
        isEventRunning = false;
        AudioManager.Instance.StopMusic();

        if (questManager.allQuestsCompletedButEnd)
        {
            ObjectiveManager.UpdateObjectiveText("Lock the main entrance.", true);
        }
        else
        {
            ObjectiveManager.UpdateObjectiveText(ObjectiveManager.Instance.defaultObjText, true);
        }

        Debug.Log("Power outage event completed.");
    }

    public void TriggerCanvasFadeIn(bool loadRestart)
    {
        StartCoroutine(FadeCanvasGroupAlpha(1, loadRestart));
    }

    private IEnumerator FadeCanvasGroupAlpha(float targetAlpha, bool loadRestart = true)
    {
        float startAlpha = canvasGroup.alpha;
        float elapsedTime = 0f;

        // This will allow the fade to happen even if time scale is set to 0 (like during a pause)
        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsedTime / fadeDuration);
            yield return null;
        }

        canvasGroup.alpha = targetAlpha;
        if (loadRestart)
        {
            Time.timeScale = 1f; // Ensure time scale is reset before loading a new scene
            SceneManager.LoadScene("Restart");
        }
    }
}
