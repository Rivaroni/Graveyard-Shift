using UnityEngine;
using TMPro;

public class GameTimer : MonoBehaviour
{
    public bool timerIsRunning = false;
    public TextMeshProUGUI timeText; // Reference to the TextMeshProUGUI component
    public ClockAnimator clockAnimator; // Reference to the ClockAnimator component

    private float currentTime = 0f; // Time elapsed since the start of the game

    private void Start()
    {
        timerIsRunning = true;
    }

    private void Update()
    {
        if (timerIsRunning)
        {
            currentTime += Time.deltaTime;
            UpdateTimerDisplay();
            clockAnimator.UpdateClock(currentTime); // Update the clock with the current time
        }
    }

    private void UpdateTimerDisplay()
    {
        float minutes = Mathf.FloorToInt(currentTime / 60);
        float seconds = Mathf.FloorToInt(currentTime % 60);
        float fraction = currentTime - Mathf.Floor(currentTime);

        timeText.text = string.Format("{0:00}:{1:00}.{2:00}", minutes, seconds, Mathf.FloorToInt(fraction * 100));
    }

    public void StopTimerAndSave()
    {
        timerIsRunning = false;
        SaveTime(currentTime);
    }

    private void SaveTime(float time)
    {
        // Save the current time
        PlayerPrefs.SetFloat("CurrentTime", time);

        // Check and update the best time
        if (PlayerPrefs.HasKey("BestTime"))
        {
            float bestTime = PlayerPrefs.GetFloat("BestTime");
            if (time < bestTime) // Assuming lower time is better (e.g., a speedrun)
            {
                PlayerPrefs.SetFloat("BestTime", time);
                Debug.Log("New best time!");
            }
        }
        else
        {
            PlayerPrefs.SetFloat("BestTime", time);
            Debug.Log("First recorded time, setting as best time!");
        }

        PlayerPrefs.Save();
        Debug.Log("Current time: " + time + " seconds saved.");
    }

    public float GetCurrentTime()
    {
        return currentTime;
    }

    public float GetBestTime()
    {
        if (PlayerPrefs.HasKey("BestTime"))
        {
            return PlayerPrefs.GetFloat("BestTime");
        }
        return float.MaxValue; // Return a large number if no best time is set
    }
}
