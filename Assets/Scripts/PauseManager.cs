using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using System.Collections;

public class PauseManager : MonoBehaviour
{
    public static bool GameIsPaused = false;

    public GameObject pauseMenuUI;
    public GameObject optionMenuUI;
    public GameObject controlsMenuUI;
    public GameObject quitConfirmationUI;

    public AudioMixer audioMixer;
    public string sfxVolumeParameter = "SFXVolume";
    public string musicVolumeParameter = "MusicVolume";

    private float defaultMusicVolume;
    private float defaultSFXVolume;

    [SerializeField] private Animator animator;
    [SerializeField] private string openAnimationName;


    private void Awake()
    {
        // Check if another instance of PauseManager already exists
        if (FindObjectsOfType<PauseManager>().Length > 1)
        {
            Destroy(gameObject); // Destroy this instance because another one already exists
        }
        else
        {
            DontDestroyOnLoad(gameObject); // Make this PauseManager persistent across scenes
        }

        // Find the PauseMenuCanvas and make it persistent too
        GameObject pauseMenuCanvas = GameObject.Find("PauseMenuCanvas");
        if (pauseMenuCanvas != null)
        {
            DontDestroyOnLoad(pauseMenuCanvas);
        }

        // Store the default volumes
        audioMixer.GetFloat(sfxVolumeParameter, out defaultSFXVolume);
        audioMixer.GetFloat(musicVolumeParameter, out defaultMusicVolume);
    }



    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (GameIsPaused)
            {
                Resume();
            }
            else
            {
                Pause();
            }
        }
    }

    void Pause()
    {
        pauseMenuUI.SetActive(true);
        Time.timeScale = 0f;
        GameIsPaused = true;

        // Pause all SFX
        PauseSFX();

        AudioManager.Instance.PlaySFXPitch("select");

        // Retrieve the user's saved preferences for SFX and Music volumes
        float sfxVolume = PlayerPrefs.GetFloat("SFXVolume", defaultSFXVolume);
        float musicVolume = PlayerPrefs.GetFloat("MusicVolume", defaultMusicVolume);

        // Apply a muffled effect to the music volume
        float muffledVolume = musicVolume - 15f; // You can adjust this value to get the desired muffled effect

        // Now set the mixer volumes based on these calculations
        audioMixer.SetFloat(sfxVolumeParameter, Mathf.Clamp(sfxVolume - 10f, -80f, 0f)); // Muffle SFX by subtracting 10 from the stored SFX volume
        audioMixer.SetFloat(musicVolumeParameter, Mathf.Max(muffledVolume, -80f)); // Apply muffled effect but ensure it's not below the minimum

        // Show the cursor and unlock it
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }



    public void Resume()
    {
        pauseMenuUI.SetActive(false);
        optionMenuUI.SetActive(false);
        controlsMenuUI.SetActive(false);
        Time.timeScale = 1f;
        GameIsPaused = false;

        // Resume all SFX
        ResumeSFX();

        AudioManager.Instance.PlaySFXPitch("select");

        // Retrieve the user's saved preferences for SFX and Music volumes
        float sfxVolume = PlayerPrefs.GetFloat("SFXVolume", defaultSFXVolume);
        float musicVolume = PlayerPrefs.GetFloat("MusicVolume", defaultMusicVolume);

        // Reset the mixer volumes to the user's saved preferences
        audioMixer.SetFloat(sfxVolumeParameter, sfxVolume);
        audioMixer.SetFloat(musicVolumeParameter, musicVolume);

        // Hide the cursor and lock it
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }


    public void QuitGame()
    {
        ShowQuitConfirmation();
    }

    private void ShowQuitConfirmation()
    {
        quitConfirmationUI.SetActive(true);
        // It's a good idea to also make the cursor visible when showing any kind of confirmation dialog
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    public void ConfirmQuit()
    {
        Application.Quit();
    }

    public void CancelQuit()
    {
        quitConfirmationUI.SetActive(false);
        // If the game is still paused, don't hide the cursor yet
        if (!GameIsPaused)
        {
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;
        }
    }

    public void Restart()
    {
        if(animator == null)
        {
            animator = GameObject.FindGameObjectWithTag("Circle").GetComponent<Animator>();
        }

        if (animator != null && !string.IsNullOrEmpty(openAnimationName))
        {
            animator.Play(openAnimationName);
        }

        Resume();

        StartCoroutine(LoadSceneAfterDelay(1.7f));
        
    }

    private IEnumerator LoadSceneAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay); // Wait for the duration of the animation
        SceneManager.LoadScene("Main");
    }

    public void PauseSFX()
    {
        audioMixer.SetFloat(sfxVolumeParameter, -80f); // This effectively mutes the SFX
    }

    public void ResumeSFX()
    {
        float sfxVolume = PlayerPrefs.GetFloat("SFXVolume", defaultSFXVolume);
        audioMixer.SetFloat(sfxVolumeParameter, sfxVolume);
    }


}

