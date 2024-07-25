using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class AudioClipVolumePair
{
    public AudioClip clip;
    public float volume = 1f;
}

public class AmbMusicManager : MonoBehaviour
{
    public float initialDelay = 5f; // Initial delay before playing the first music
    public float minCooldown = 5f; // Minimum cooldown between music tracks
    public float maxCooldown = 10f; // Maximum cooldown between music tracks

    public List<AudioClipVolumePair> audioClipVolumePairs = new List<AudioClipVolumePair>(); // List to store clips and their volumes

    private List<AudioClip> playedClips = new List<AudioClip>(); // List to keep track of played clips
    private Coroutine musicCoroutine; // To keep track of the current music coroutine

    private void Start()
    {
        musicCoroutine = StartCoroutine(PlayAmbientMusicWithDelay(initialDelay));
    }

    private void Update()
    {
       // if (Input.GetKeyDown(KeyCode.P))
      //  {
      ////      SkipToNextSong();
       // }
    }

    private IEnumerator PlayAmbientMusicWithDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        PlayRandomAmbientMusic();
    }

    private void PlayRandomAmbientMusic()
    {
        AudioManager audioManager = AudioManager.Instance;

        if (audioClipVolumePairs.Count == 0)
        {
            Debug.LogError("No ambient music clips available.");
            return;
        }

        List<AudioClipVolumePair> availablePairs = new List<AudioClipVolumePair>(audioClipVolumePairs);
        availablePairs.RemoveAll(pair => playedClips.Contains(pair.clip));

        // If all clips have been played, reset the playedClips list
        if (availablePairs.Count == 0)
        {
            playedClips.Clear();
            availablePairs = new List<AudioClipVolumePair>(audioClipVolumePairs);
            Debug.Log("All clips have been played. Resetting the played list.");
        }

        AudioClipVolumePair pairToPlay = availablePairs[Random.Range(0, availablePairs.Count)];
        playedClips.Add(pairToPlay.clip);

        audioManager.musicSource.clip = pairToPlay.clip;
        audioManager.musicSource.volume = pairToPlay.volume;
        audioManager.musicSource.Play();

        musicCoroutine = StartCoroutine(CooldownBeforeNextTrack());
    }

    private IEnumerator CooldownBeforeNextTrack()
    {
        AudioManager audioManager = AudioManager.Instance;

        yield return new WaitUntil(() => !audioManager.musicSource.isPlaying);

        float cooldown = Random.Range(minCooldown, maxCooldown);
        yield return new WaitForSeconds(cooldown);

        PlayRandomAmbientMusic();
    }

    public void StopAllMusic()
    {
        AudioManager audioManager = AudioManager.Instance;

        if (audioManager.musicSource.isPlaying)
        {
            audioManager.musicSource.Stop();
        }
    }

    public void SkipToNextSong()
    {
        StopAllMusic();

        if (musicCoroutine != null)
        {
            StopCoroutine(musicCoroutine);
        }

        PlayRandomAmbientMusic();
    }
}
