using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using System.Collections;

public class PauseManager : MonoBehaviour
{
    public static bool GameIsPaused = false;

    public GameObject pauseMenuUI;
    public GameObject optionMenuUI;
    public GameObject quitConfirmationUI;

    public AudioMixer audioMixer;
    public string sfxVolumeParameter = "SFXVolume";
    public string musicVolumeParameter = "MusicVolume";

    private float defaultMusicVolume;
    private float defaultSFXVolume;
    private float currentSFXVolume;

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
        float musicVolume = PlayerPrefs.GetFloat("MusicVolume", defaultMusicVolume);
        audioMixer.GetFloat(sfxVolumeParameter, out currentSFXVolume); // Get the current SFX volume

        // Apply a muffled effect to the music volume
        float muffledVolume = musicVolume - 15f; // You can adjust this value to get the desired muffled effect

        // Set the mixer volumes based on these calculations
        audioMixer.SetFloat(sfxVolumeParameter, Mathf.Clamp(currentSFXVolume - 10f, -80f, 0f)); // Subtract 10 from the current SFX volume
        audioMixer.SetFloat(musicVolumeParameter, Mathf.Max(muffledVolume, -80f)); // Apply muffled effect but ensure it's not below the minimum

        // Show the cursor and unlock it
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }


    public void Resume()
    {
        pauseMenuUI.SetActive(false);
        optionMenuUI.SetActive(false);
        Time.timeScale = 1f;
        GameIsPaused = false;

        // Resume all SFX
        ResumeSFX();

        AudioManager.Instance.PlaySFXPitch("select");

        // Retrieve the user's saved preferences for SFX and Music volumes
        float musicVolume = PlayerPrefs.GetFloat("MusicVolume", defaultMusicVolume);

        // Reset the mixer volumes to the user's saved preferences
        audioMixer.SetFloat(sfxVolumeParameter, currentSFXVolume); // Restore the original SFX volume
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
        audioMixer.GetFloat(sfxVolumeParameter, out currentSFXVolume); // Save the current SFX volume
        audioMixer.SetFloat(sfxVolumeParameter, Mathf.Clamp(currentSFXVolume - 10f, -80f, 0f)); // Subtract 10 from the current SFX volume
    }


    public void ResumeSFX()
    {
        audioMixer.SetFloat(sfxVolumeParameter, currentSFXVolume); // Restore the original SFX volume
    }



}

