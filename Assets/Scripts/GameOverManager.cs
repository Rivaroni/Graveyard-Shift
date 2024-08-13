using UnityEngine;
using System.Collections;
using UnityEngine.SceneManagement;

public class GameOverManager : MonoBehaviour
{
    public bool gameOverScene = false;

    public void PlayBubblePop()
    {
        AudioManager.Instance.PlaySFXPitch("sfx_bubblepop", 0.05f);
    }

    // public DelayVideo delayVideo;
    private void Start()
    {
        // Unlock the mouse cursor
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if(gameOverScene)
            AudioManager.Instance.PlayMusic("mus_gameover", 0.2f, false);
        else
        {
            int num = Random.Range(0, 3);
            AudioManager.Instance.PlayMusic($"mus_restart0{num}",0.2f, false);
        }
            
        //delayVideo.PlayBubbleVideo();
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
        yield return new WaitForSeconds(0.5f);
        Debug.Log("QUIT!");
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
