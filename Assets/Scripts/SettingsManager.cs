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
    public GameObject playerHud;
    public Toggle playerHudToggle;
    public Image playerHudToggleImage;
    public Sprite playerHudOnSprite;
    public Sprite playerHudOffSprite;

    private void Awake()
    {
        LoadSettings();
    }

    private void Start()
    {
        float mouseSensitivityX = PlayerPrefs.GetFloat("MouseSensitivityX", defaultMouseSensitivityX);
        float mouseSensitivityY = PlayerPrefs.GetFloat("MouseSensitivityY", defaultMouseSensitivityY);

        if (sensitivitySliderX != null)
        {
            sensitivitySliderX.value = mouseSensitivityX;
        }

        if (sensitivitySliderY != null)
        {
            sensitivitySliderY.value = mouseSensitivityY;
        }

        UpdateSFXVolumeText(PlayerPrefs.GetFloat("SFXVolume", 1.0f));
        UpdateMusicVolumeText(PlayerPrefs.GetFloat("MusicVolume", 1.0f));
        UpdateMouseXText(mouseSensitivityX);
        UpdateMouseYText(mouseSensitivityY);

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
        fullscreenToggleImage.sprite = isFullscreen ? fullscreenOnSprite : fullscreenOffSprite;
    }

    public void SetPlayerHUD(bool isHUD)
    {
        playerHud.SetActive(isHUD);
        PlayerPrefs.SetInt("HUD", isHUD ? 1 : 0);
        playerHudToggleImage.sprite = isHUD ? playerHudOnSprite : playerHudOffSprite;
    }


    public void PlayClickSFX()
    {
        if(AudioManager.Instance != null)
            AudioManager.Instance.PlaySFXPitch("sfx_click", 0.4f);
    }

    public float GetMouseSensitivityX()
    {
        return PlayerPrefs.GetFloat("MouseSensitivityX", defaultMouseSensitivityX);
    }

    public void SetMouseSensitivityX(float sensitivity)
    {
        PlayerPrefs.SetFloat("MouseSensitivityX", sensitivity);
        PlayerPrefs.Save();
        UpdateMouseXText(sensitivity);
        TryUpdatePlayerSensitivity();
    }

    public float GetMouseSensitivityY()
    {
        return PlayerPrefs.GetFloat("MouseSensitivityY", defaultMouseSensitivityY);
    }

    public void SetMouseSensitivityY(float sensitivity)
    {
        PlayerPrefs.SetFloat("MouseSensitivityY", sensitivity);
        PlayerPrefs.Save();
        UpdateMouseYText(sensitivity);
        TryUpdatePlayerSensitivity();
    }

    private void UpdateSFXVolumeText(float dB)
    {
        if (sfxVolumeText != null)
        {
            dB = Mathf.Clamp(dB, -80f, 0f);
            float volumePercent = (dB + 80) / 80 * 100;
            volumePercent = Mathf.Clamp(volumePercent, 0f, 100f);
            sfxVolumeText.text = $"{Mathf.RoundToInt(volumePercent)}%";
        }
    }

    private void UpdateMusicVolumeText(float dB)
    {
        if (musicVolumeText != null)
        {
            dB = Mathf.Clamp(dB, -80f, 0f);
            float volumePercent = (dB + 80) / 80 * 100;
            volumePercent = Mathf.Clamp(volumePercent, 0f, 100f);
            musicVolumeText.text = $"{Mathf.RoundToInt(volumePercent)}%";
        }
    }

    private void UpdateMouseXText(float sensitivity)
    {
        if (mouseXText != null)
        {
            mouseXText.text = $"X: {sensitivity.ToString("F1")}";
        }
    }

    private void UpdateMouseYText(float sensitivity)
    {
        if (mouseYText != null)
        {
            mouseYText.text = $"Y: {sensitivity.ToString("F1")}";
        }
    }

    public void OnMouseSensitivityXChanged(float newSensitivityX)
    {
        SetMouseSensitivityX(newSensitivityX);
    }

    public void OnMouseSensitivityYChanged(float newSensitivityY)
    {
        SetMouseSensitivityY(newSensitivityY);
    }

    private void TryUpdatePlayerSensitivity()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                player = playerObject.GetComponent<PlayerController>();
            }
        }

        if (player != null)
        {
            player.lookSensitivityX = GetMouseSensitivityX();
            player.lookSensitivityY = GetMouseSensitivityY();
        }
    }

    private void LoadSettings()
    {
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
            fullscreenToggleImage.sprite = isFullscreen ? fullscreenOnSprite : fullscreenOffSprite;
        }

        if (PlayerPrefs.HasKey("HUD"))
        {
            bool isHUD = PlayerPrefs.GetInt("HUD") == 1;
            SetPlayerHUD(isHUD);

            if (playerHudToggle != null)
            {
                playerHudToggle.isOn = isHUD;
            }
            playerHudToggleImage.sprite = isHUD ? playerHudOnSprite : playerHudOffSprite;
        }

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
