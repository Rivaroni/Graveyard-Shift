using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using TMPro;

public class GameOverManager : MonoBehaviour
{
    public bool gameOverScene = false;
    public TextMeshProUGUI currentTimeText; // Reference to the TextMeshProUGUI component for current time
    public TextMeshProUGUI bestTimeText;    // Reference to the TextMeshProUGUI component for best time
    public TextMeshProUGUI hintText;        // Reference to the TextMeshProUGUI component for hint text

    // Keep the original list of all hints intact
    private readonly List<string> allHints = new List<string>
    {
        "If you've been caught, try to find the nearest hiding spot to escape.",
        "Slasher loves a good distraction. Use dropped items to lead him away.",
        "Plan your escape routes. Hiding spots could be the key to your survival!",
        "Outrun the Slasher if you’re quick enough. Closing doors behind you helps slow him down!",
        "Lost? Look for lanterns—they’ll guide you to your next task.",
        "Silence is golden. Crouch to make less noise and avoid the Slasher.",
        "Need speed? Sprint with caution—the Slasher can hear you coming!",
        "Press 'F' to pick up and drop items. Use them to your advantage!",
        "Remember where the generator and boat mobile are. You’ll need them later!",
        "Check your to-do list with 'I'—you never know what secrets it holds!",
        "Need a break? Subscribe to Michael Rivera on YouTube for behind-the-scenes action!",
        "The dumpster hides secrets. Did you catch the SpongeBob references?",
        "Who’s flickering the lights? Could it be... Nosferatu?",
        "24-hour service? Not for this pay! We’re clocking out early!",
        "Looking for colored pans? They’re hidden well, so keep searching!",
        "The phone might ring. It’s up to you whether to pick up or ignore it.",
        "When the power goes out, the Slasher will be on the hunt. Get that generator back on, fast!"
    };

    private List<string> availableHints; // Hints that haven't been shown yet
    private List<string> shownHints = new List<string>();
    private const string ShownHintsKey = "ShownHints";

    private void Start()
    {
        // Unlock the mouse cursor
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (gameOverScene)
        {
            AudioManager.Instance.PlayMusic("mus_gameover", 0.6f, false);
            DisplayTimes();
        }
        else
        {
            int num = Random.Range(0, 3);
            AudioManager.Instance.PlayMusic($"mus_restart0{num}", 0.6f, false);
            InitializeHints();
            ShowRandomHint();
            SaveShownHints();
        }
    }

    private void DisplayTimes()
    {
        // Get the current and best times from PlayerPrefs
        float currentTime = PlayerPrefs.GetFloat("CurrentTime", 0f);
        float bestTime = PlayerPrefs.GetFloat("BestTime", 0f);

        // Format the time as hours:minutes:seconds or minutes:seconds (e.g., 1:10:00 or 10:00)
        string currentFormatted = FormatTime(currentTime);
        string bestFormatted = FormatTime(bestTime);

        // Update the TextMeshPro components
        currentTimeText.text = $"{currentFormatted}";
        bestTimeText.text = $"{bestFormatted}";
    }

    private string FormatTime(float timeInSeconds)
    {
        int hours = Mathf.FloorToInt(timeInSeconds / 3600);
        int minutes = Mathf.FloorToInt((timeInSeconds % 3600) / 60);
        int seconds = Mathf.FloorToInt(timeInSeconds % 60);  // Round down to the nearest second

        if (hours > 0)
        {
            // Display hours:minutes:seconds if hours is greater than 0
            return string.Format("{0}:{1:00}:{2:00}", hours, minutes, seconds);
        }
        else
        {
            // Display minutes:seconds if hours is 0
            return string.Format("{0:00}:{1:00}", minutes, seconds);
        }
    }

    private void InitializeHints()
    {
        // Initialize availableHints with all hints
        availableHints = new List<string>(allHints);

        // Load shown hints from PlayerPrefs
        LoadShownHints();

        // Remove shown hints from availableHints
        availableHints.RemoveAll(hint => shownHints.Contains(hint));

        // If all hints have been shown, reset the shownHints and refill availableHints
        if (availableHints.Count == 0)
        {
            shownHints.Clear();
            availableHints = new List<string>(allHints);
        }
    }

    private void ShowRandomHint()
    {
        if (availableHints.Count == 0)
        {
            // All hints have been shown; reset
            shownHints.Clear();
            availableHints = new List<string>(allHints);
        }

        // Select a random hint from availableHints
        int randomIndex = Random.Range(0, availableHints.Count);
        string selectedHint = availableHints[randomIndex];

        // Display the hint
        hintText.text = selectedHint;

        // Update the lists
        shownHints.Add(selectedHint);
        availableHints.RemoveAt(randomIndex);
    }

    private void SaveShownHints()
    {
        // Use '|' as the delimiter instead of ','
        PlayerPrefs.SetString(ShownHintsKey, string.Join("|", shownHints));
        PlayerPrefs.Save();
    }

    private void LoadShownHints()
    {
        shownHints.Clear();

        if (PlayerPrefs.HasKey(ShownHintsKey))
        {
            string shownHintsString = PlayerPrefs.GetString(ShownHintsKey);

            if (!string.IsNullOrEmpty(shownHintsString))
            {
                // Split using '|' instead of ','
                shownHints.AddRange(shownHintsString.Split(new[] { '|' }, System.StringSplitOptions.RemoveEmptyEntries));
            }
        }
    }

    public void PlayBubblePop()
    {
        AudioManager.Instance.PlaySFXPitch("sfx_bubblepop", 0.05f);
    }

    public void PlayClickSFX()
    {
        AudioManager.Instance.PlaySFXPitch("sfx_click", 0.4f);
    }

    public void PlayExitSFX()
    {
        AudioManager.Instance.PlaySFXPitch("sfx_exit", 0.6f);
    }

    public void StopMusic()
    {
        AudioManager.Instance.StopMusic();
    }

    // Function to load the Main scene
    public void LoadMainScene()
    {
        SceneManager.LoadScene("Main");
    }

    // Function to load the Menu scene
    public void LoadMenuScene()
    {
        SceneManager.LoadScene("Menu");
    }

    public void QuitGame()
    {
        StartCoroutine(QuitGameAfterDelay());
    }

    private IEnumerator QuitGameAfterDelay()
    {
        yield return new WaitForSecondsRealtime(0.5f);
        Debug.Log("QUIT!");
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
