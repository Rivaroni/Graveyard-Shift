using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BubbleLoad : MonoBehaviour
{
    public DelayVideo bubbleVideo;
    public MainMenuManager menuManager;

    public void PlayBubbleVideoStart()
    {
        if(bubbleVideo != null)
            bubbleVideo.PlayBubbleVideo();
    }

    public void PlayGame()
    {
        if(menuManager != null)
            menuManager.PlayGame();
    }
}
