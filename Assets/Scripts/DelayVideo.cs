using System.Collections;
using UnityEngine;
using UnityEngine.Video;

public class DelayVideo : MonoBehaviour
{
    private VideoPlayer videoPlayer;

    void Start()
    {
        videoPlayer = GetComponent<VideoPlayer>();
        MoveAfterDelay(0.2f);
    }

    public void MoveAfterDelay(float delay = 0.5f)
    {
        StartCoroutine(MoveCoroutine(delay));
    }

    // Coroutine that handles the delay and movement
    private IEnumerator MoveCoroutine(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        videoPlayer.Pause();

        // Get the current local position of the GameObject
        Vector3 currentLocalPosition = gameObject.transform.localPosition;

        // Move the GameObject only on the local Z axis
        gameObject.transform.localPosition = new Vector3(currentLocalPosition.x, currentLocalPosition.y, 0.4f);

        if (videoPlayer != null)
        {
            // Assuming you want to unmute the first audio track (0)
            videoPlayer.SetDirectAudioMute(0, false);
        }
    }

    // Function to play the bubble video from the beginning
    public void PlayBubbleVideo()
    {
        if (videoPlayer != null)
        {
            videoPlayer.frame = 0; // Restart the video from the first frame
            videoPlayer.Play(); // Plays the video
        }
    }

    // Function to play the bubble video after a delay
    public void PlayBubbleVideoAfterDelay(float delay)
    {
        StartCoroutine(PlayVideoAfterDelayCoroutine(delay));
    }

    // Coroutine that handles the delay before playing the video
    private IEnumerator PlayVideoAfterDelayCoroutine(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        PlayBubbleVideo();
    }
}
