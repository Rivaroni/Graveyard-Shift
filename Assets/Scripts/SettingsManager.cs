using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;
using TMPro;
using EvolveGames;
using UnityEngine.SceneManagement;

public class SettingsManager : MonoBehaviour
{
    public static SettingsManager Instance { get; private set; }
    public AudioMixer audioMixer;

    // Default sensitivity values
    private const float defaultMouseSensitivityX = 1.0f;
    private const float defaultMouseSensitivityY = 1.0f;

    public Slider sensitivitySliderX;
    public Slider sensitivitySliderY;
    public Slider sfxSlider;
    public Slider musicSlider;

    public Toggle fullscreenToggle;

    public TextMeshProUGUI sfxVolumeText;
    public TextMeshProUGUI musicVolumeText;
    public TextMeshProUGUI mouseXText;
    public TextMeshProUGUI mouseYText;

    public Image fullscreenToggleImage;
    public Sprite fullscreenOnSprite;
    public Sprite fullscreenOffSprite;

    public PlayerController player;


    private void Awake()
    {

            // Singleton pattern
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }

        LoadSettings();
    }


    private void Start()
    {
        // Load saved settings
        float mouseSensitivityX = PlayerPrefs.GetFloat("MouseSensitivityX", defaultMouseSensitivityX);
        float mouseSensitivityY = PlayerPrefs.GetFloat("MouseSensitivityY", defaultMouseSensitivityY);

        // Initialize sliders
        if (sensitivitySliderX != null)
        {
            sensitivitySliderX.value = mouseSensitivityX;
        }

        if (sensitivitySliderY != null)
        {
            sensitivitySliderY.value = mouseSensitivityY;
        }

        UpdateSFXVolumeText(PlayerPrefs.GetFloat("SFXVolume", 1.0f)); // Assuming default is 1.0f
        UpdateMusicVolumeText(PlayerPrefs.GetFloat("MusicVolume", 1.0f)); // Assuming default is 1.0f
        UpdateMouseXText(PlayerPrefs.GetFloat("MouseSensitivityX", defaultMouseSensitivityX));
        UpdateMouseYText(PlayerPrefs.GetFloat("MouseSensitivityY", defaultMouseSensitivityY));

        LoadSettings();

    }

    public void SetSFXVolume(float volume)
    {
        audioMixer.SetFloat("SFXVolume", volume);
        PlayerPrefs.SetFloat("SFXVolume", volume);
        UpdateSFXVolumeText(volume);
    }

    public void SetMusicVolume(float volume)
    {
        audioMixer.SetFloat("MusicVolume", volume);
        PlayerPrefs.SetFloat("MusicVolume", volume);
        UpdateMusicVolumeText(volume);
    }

    public void SetFullscreen(bool isFullscreen)
    {
        Screen.fullScreen = isFullscreen;
        PlayerPrefs.SetInt("Fullscreen", isFullscreen ? 1 : 0);

        // Change the sprite based on the fullscreen state
        fullscreenToggleImage.sprite = isFullscreen ? fullscreenOnSprite : fullscreenOffSprite;
    }

    public float GetMouseSensitivityX()
    {
        return PlayerPrefs.GetFloat("MouseSensitivityX", defaultMouseSensitivityX);
    }

    public void SetMouseSensitivityX(float sensitivity)
    {
        PlayerPrefs.SetFloat("MouseSensitivityX", sensitivity);
        PlayerPrefs.Save(); // Save changes immediately
        UpdateMouseXText(sensitivity);

    }

    public float GetMouseSensitivityY()
    {
        return PlayerPrefs.GetFloat("MouseSensitivityY", defaultMouseSensitivityY);
    }

    public void SetMouseSensitivityY(float sensitivity)
    {
        PlayerPrefs.SetFloat("MouseSensitivityY", sensitivity);
        PlayerPrefs.Save(); // Save changes immediately
        UpdateMouseYText(sensitivity);

    }

    private void UpdateSFXVolumeText(float dB)
    {
        if (sfxVolumeText != null)
        {
            dB = Mathf.Clamp(dB, -80f, 0f); // Ensure dB is within the expected range
            float volumePercent = (dB + 80) / 80 * 100;
            volumePercent = Mathf.Clamp(volumePercent, 0f, 100f); // Clamp percentage to 0-100%
            sfxVolumeText.text = $"{Mathf.RoundToInt(volumePercent)}%";
        }
    }

    private void UpdateMusicVolumeText(float dB)
    {
        if (musicVolumeText != null)
        {
            dB = Mathf.Clamp(dB, -80f, 0f); // Ensure dB is within the expected range
            float volumePercent = (dB + 80) / 80 * 100;
            volumePercent = Mathf.Clamp(volumePercent, 0f, 100f); // Clamp percentage to 0-100%
            musicVolumeText.text = $"{Mathf.RoundToInt(volumePercent)}%";
        }
    }



    private void UpdateMouseXText(float sensitivity)
    {
        if (mouseXText != null)
        {
            mouseXText.text = $"X: {sensitivity.ToString("F1")}"; // "F2" formats to 2 decimal places
        }
    }

    private void UpdateMouseYText(float sensitivity)
    {
        if (mouseYText != null)
        {
            mouseYText.text = $"Y: {sensitivity.ToString("F1")}"; // "F2" formats to 2 decimal places
        }
    }

    public void OnMouseSensitivityXChanged(float newSensitivityX)
    {
        SetMouseSensitivityX(newSensitivityX);
        TryUpdatePlayerSensitivity();
    }

    public void OnMouseSensitivityYChanged(float newSensitivityY)
    {
        SetMouseSensitivityY(newSensitivityY);
        TryUpdatePlayerSensitivity();
    }


    private void TryUpdatePlayerSensitivity()
    {
        // Find the PlayerController only if the player is null.
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("GameController");
            if (playerObject != null)
            {
                player = playerObject.GetComponent<PlayerController>();
            }
        }

        // If we've found the PlayerController, update its sensitivity.
        if (player != null)
        {
            player.lookSensitivityX = PlayerPrefs.GetFloat("MouseSensitivityX", defaultMouseSensitivityX);
            player.lookSensitivityY = PlayerPrefs.GetFloat("MouseSensitivityY", defaultMouseSensitivityY);
        }
    }


    private void LoadSettings()
    {
        // Load and set volume settings
        if (PlayerPrefs.HasKey("SFXVolume"))
        {
            float sfxVolume = PlayerPrefs.GetFloat("SFXVolume");
            SetSFXVolume(sfxVolume);
            if (sfxSlider != null)
            {
                sfxSlider.value = sfxVolume;
            }
        }

        if (PlayerPrefs.HasKey("MusicVolume"))
        {
            float musicVolume = PlayerPrefs.GetFloat("MusicVolume");
            SetMusicVolume(musicVolume);
            if (musicSlider != null)
            {
                musicSlider.value = musicVolume;
            }
        }

        if (PlayerPrefs.HasKey("Fullscreen"))
        {
            bool isFullscreen = PlayerPrefs.GetInt("Fullscreen") == 1;
            SetFullscreen(isFullscreen);

            if (fullscreenToggle != null)
            {
                fullscreenToggle.isOn = isFullscreen;
            }

            // Ensure the fullscreen toggle sprite is correct when loading settings
            fullscreenToggleImage.sprite = isFullscreen ? fullscreenOnSprite : fullscreenOffSprite;
        }

        // Load and set mouse sensitivity settings
        if (sensitivitySliderX != null)
        {
            sensitivitySliderX.value = PlayerPrefs.GetFloat("MouseSensitivityX", defaultMouseSensitivityX);
        }

        if (sensitivitySliderY != null)
        {
            sensitivitySliderY.value = PlayerPrefs.GetFloat("MouseSensitivityY", defaultMouseSensitivityY);
        }
    }

    private void OnApplicationQuit()
    {
        PlayerPrefs.Save();
    }
}
