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

    // Coroutine that handles the delay and deactivation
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
            // Assuming you want to mute the first audio track (0)
            videoPlayer.SetDirectAudioMute(0, false);
        }
    }

    public void PlayBubbleVideo()
    {
        videoPlayer.Play();
    }
}
