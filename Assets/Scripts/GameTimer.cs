using UnityEngine;
using TMPro;

public class GameTimer : MonoBehaviour
{
    public float timeRemaining = 600f; // 10 minutes in seconds
    public bool timerIsRunning = false;
    public TextMeshProUGUI timeText; // Reference to the TextMeshProUGUI component
    public ClockAnimator clockAnimator; // Reference to the ClockAnimator component

    private float savedTime; // Variable to save the time remaining when the timer stops

    private void Start()
    {
        timerIsRunning = true;
        savedTime = timeRemaining;
    }

    private void Update()
    {
        if (timerIsRunning)
        {
            if (timeRemaining > 0)
            {
                timeRemaining -= Time.deltaTime;
                if (timeRemaining < 0) timeRemaining = 0; // Ensure timeRemaining doesn't go negative
                UpdateTimerDisplay();
                clockAnimator.UpdateClock(600f - timeRemaining); // Update the clock
            }
            else
            {
                timerIsRunning = false;
                timeRemaining = 0; // Ensure the timer stops exactly at zero
                UpdateTimerDisplay();
                TimeUp();
            }
        }
    }

    private void UpdateTimerDisplay()
    {
        float minutes = Mathf.FloorToInt(timeRemaining / 60);
        float seconds = Mathf.FloorToInt(timeRemaining % 60);
        float fraction = timeRemaining - Mathf.Floor(timeRemaining);

        timeText.text = string.Format("{0:00}:{1:00}.{2:00}", minutes, seconds, Mathf.FloorToInt(fraction * 100));
    }

    private void TimeUp()
    {
        Debug.Log("Time's up!");
        // Add your game over or jump scare logic here
    }

    public void StopTimer()
    {
        timerIsRunning = false;
        savedTime = timeRemaining;
        Debug.Log("Timer stopped. Time remaining: " + savedTime);
        // Add any additional logic needed when the timer stops
    }

    public float GetTimeRemaining()
    {
        return savedTime;
    }
}
