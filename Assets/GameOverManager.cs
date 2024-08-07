using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOverManager : MonoBehaviour
{
   // public DelayVideo delayVideo;
    private void Start()
    {
        // Unlock the mouse cursor
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        //delayVideo.PlayBubbleVideo();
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

    // Function to quit the application
    public void QuitGame()
    {
        Application.Quit();

        // If you are running this in the Unity editor, you might want to stop playing in the editor as well
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
