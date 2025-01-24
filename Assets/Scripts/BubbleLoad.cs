using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BubbleLoad : MonoBehaviour
{
    public DelayVideo bubbleVideo;
    public MainMenuManager menuManager;
    public GameOverManager gameOverManager;

    private void Awake()
    {
        bubbleVideo = FindObjectOfType<DelayVideo>();
    }

    public void PlayBubbleVideoStart()
    {
        if(bubbleVideo != null)
            bubbleVideo.PlayBubbleVideoAfterDelay(0.05f);
    }

    public void PlayGameStart()
    {
        if(menuManager != null)
            menuManager.PlayGame();
    }

    public void MainMenuStart()
    {
        if (gameOverManager != null)
            gameOverManager.LoadMenuScene();
    }

    public void QuitGameStart()
    {
        if (menuManager != null)
            menuManager.QuitGame();
    }
}
