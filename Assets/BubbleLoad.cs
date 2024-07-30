using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BubbleLoad : MonoBehaviour
{
    public DelayVideo bubbleVideo;
    public MainMenuManager menuManager;

    public void PlayBubbleVideo()
    {
        bubbleVideo.PlayBubbleVideo();
    }

    public void PlayGame()
    {
        menuManager.PlayGame();
    }
}
