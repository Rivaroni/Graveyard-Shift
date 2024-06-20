using UnityEngine;
using System.Collections;

public class GameManager : MonoBehaviour
{
    public PowerOutageEventManager powerOutageEventManager;
    public GameTimer gameTimer;
    public SlasherManager slasherManager;
    public CanvasGroup canvasGroup; // Reference to the CanvasGroup you want to fade in

    public float minTimeBetweenEvents = 120f; // 2 minutes in seconds
    public float maxTimeBetweenEvents = 360f; // 6 minutes in seconds
    public int minEventCount = 1;
    public int maxEventCount = 3;
    public float fadeDuration = 0.5f; // Duration of the fade-in effect

    private int currentEventCount = 0;
    private int targetEventCount;
    private bool isEventRunning = false;

    private void Start()
    {
        targetEventCount = Random.Range(minEventCount, maxEventCount + 1);
        StartCoroutine(ManageEvents());
    }

    private void Update()
    {
        float timeRemaining = gameTimer.GetTimeRemaining();
        slasherManager.UpdateDifficulty(timeRemaining);
    }

    private IEnumerator ManageEvents()
    {
        while (currentEventCount < targetEventCount)
        {
            float timeToNextEvent = Random.Range(minTimeBetweenEvents, maxTimeBetweenEvents);
            yield return new WaitForSeconds(timeToNextEvent);

            if (!isEventRunning)
            {
                StartPowerOutageEvent();
                // Wait until the event is completed before starting the next one
                yield return new WaitUntil(() => !isEventRunning);
            }
        }
    }

    private void StartPowerOutageEvent()
    {
        isEventRunning = true;
        powerOutageEventManager.StartPowerOutageEvent();
    }

    public void OnPowerOutageEventComplete()
    {
        currentEventCount++;
        isEventRunning = false;
    }

    public void TriggerCanvasFadeIn()
    {
        StartCoroutine(FadeCanvasGroupAlpha(1));
    }

    private IEnumerator FadeCanvasGroupAlpha(float targetAlpha)
    {
        float startAlpha = canvasGroup.alpha;
        float elapsedTime = 0f;

        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsedTime / fadeDuration);
            yield return null;
        }

        canvasGroup.alpha = targetAlpha;
    }
}
