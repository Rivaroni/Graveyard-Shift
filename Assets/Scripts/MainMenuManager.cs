using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuManager : MonoBehaviour
{
    private GameObject delayedGameObject;
    public GameObject optionsGameObject;
    public GameObject controlsGameObject;
    public GameObject creditsGameObject;
    private float delayTime = 0.2f;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        optionsGameObject.SetActive(false);
        controlsGameObject.SetActive(false);
        creditsGameObject.SetActive(false);
    }

    public void PlayGame()
    {
        SceneManager.LoadScene("Main");
    }

    public void QuitGame()
    {
        StartCoroutine(QuitGameAfterDelay());
    }

    public void StopAllAudio()
    {
        AudioManager.Instance.StopAllAudio();
    }

    public void StopMusic()
    {
        AudioManager.Instance.StopMusic();
    }

    private IEnumerator QuitGameAfterDelay()
    {
        yield return new WaitForSeconds(0.5f);
        Debug.Log("QUIT!");
        Application.Quit();
    }

    public void PlayBubblePop()
    {
        AudioManager.Instance.PlaySFXPitch("sfx_bubblepop", 0.05f);
    }

    public void EnableOptionsGameObjectAfterDelay()
    {
        delayedGameObject = optionsGameObject;
        StartCoroutine(EnableAfterDelayCoroutine());
    }

    public void DisableOptionsGameObjectAfterDelay()
    {
        delayedGameObject = optionsGameObject;
        AudioManager.Instance.PlaySFXPitch("sfx_exit", 0.6f);
        StartCoroutine(DisableAfterDelayCoroutine());
    }

    public void EnableControlsGameObjectAfterDelay()
    {
        delayedGameObject = controlsGameObject;
        StartCoroutine(EnableAfterDelayCoroutine());
    }

    public void DisableControlsGameObjectAfterDelay()
    {
        delayedGameObject = controlsGameObject;
        AudioManager.Instance.PlaySFXPitch("sfx_exit", 0.6f);
        StartCoroutine(DisableAfterDelayCoroutine());
    }

    public void EnableCreditsGameObjectAfterDelay()
    {
        delayedGameObject = creditsGameObject;
        StartCoroutine(EnableAfterDelayCoroutine());
    }

    public void DisableCreditsGameObjectAfterDelay()
    {
        delayedGameObject = creditsGameObject;
        AudioManager.Instance.PlaySFXPitch("sfx_exit", 0.6f);
        StartCoroutine(DisableAfterDelayCoroutine());
    }

    private IEnumerator EnableAfterDelayCoroutine()
    {
        yield return new WaitForSeconds(delayTime);
        delayedGameObject.SetActive(true);
    }

    private IEnumerator DisableAfterDelayCoroutine()
    {
        yield return new WaitForSeconds(0.9f);
        delayedGameObject.SetActive(false);
    }
}
