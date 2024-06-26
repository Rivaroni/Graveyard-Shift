using UnityEngine;
using System.Collections;

public class PhoneManager : MonoBehaviour
{
    public AudioClip[] phoneConversationClips; // Array of audio clips for conversations after picking up the phone
    public float minRingDuration = 5f; // Minimum duration for which the phone rings
    public float maxRingDuration = 15f; // Maximum duration for which the phone rings
    public float minTimeBetweenRings = 20f; // Minimum time between rings
    public float maxTimeBetweenRings = 60f; // Maximum time between rings

    private AudioSource audioSource;
    private AudioDistortionFilter distortionFilter;
    private AudioEchoFilter echoFilter;
    private AudioReverbFilter reverbFilter;
    private Collider phoneCollider;
    private bool isRinging = false;
    private bool isPickedUp = false;
    private int lastConversationClipIndex = -1;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        phoneCollider = GetComponent<Collider>();
        phoneCollider.enabled = false; // Initially disable the collider

        // Add and configure audio filters
        distortionFilter = gameObject.AddComponent<AudioDistortionFilter>();
        echoFilter = gameObject.AddComponent<AudioEchoFilter>();
        reverbFilter = gameObject.AddComponent<AudioReverbFilter>();

        ConfigureAudioFilters();

        StartCoroutine(RingPhoneRandomly());
    }

    private void ConfigureAudioFilters()
    {
        // Configure Distortion Filter
        distortionFilter.distortionLevel = 0.7f;

        // Configure Echo Filter
        echoFilter.delay = 100f;
        echoFilter.decayRatio = 0.3f;
        echoFilter.wetMix = 0.5f;
        echoFilter.dryMix = 0.5f;

        // Configure Reverb Filter
        reverbFilter.reverbPreset = AudioReverbPreset.Room;
        reverbFilter.dryLevel = -1000;
        reverbFilter.room = -2000;
        reverbFilter.reverbLevel = 500;
    }

    private void DisableAudioEffects()
    {
        distortionFilter.enabled = false;
        echoFilter.enabled = false;
        reverbFilter.enabled = false;
    }

    private void EnableAudioEffects()
    {
        distortionFilter.enabled = true;
        echoFilter.enabled = true;
        reverbFilter.enabled = true;
    }

    private IEnumerator RingPhoneRandomly()
    {
        while (true)
        {
            float waitTime = Random.Range(minTimeBetweenRings, maxTimeBetweenRings);
            yield return new WaitForSeconds(waitTime);

            RingPhone();
            float ringTime = Random.Range(minRingDuration, maxRingDuration);
            yield return new WaitForSeconds(ringTime);

            if (isRinging)
            {
                StopRinging();
                PlayPhonePickupSound(false); // Play conversation audio with a chance if not picked up
            }
        }
    }

    private void RingPhone()
    {
        isRinging = true;
        isPickedUp = false;
        phoneCollider.enabled = true; // Enable the collider when the phone starts ringing
        AudioManager.Instance.PlaySFXFromSource("sfx_phonering", audioSource, 0.5f, 1f, loop: true);
    }

    public void StopRinging()
    {
        isRinging = false;
        audioSource.Stop();
    }

    public void Interact()
    {
        if (isRinging)
        {
            StopRinging();
            isPickedUp = true;
            PlayPhonePickupSound(true); // Always play conversation audio if picked up
            Debug.Log("Phone picked up!");
            // Add any additional logic for picking up the phone
        }
        else if (isPickedUp)
        {
            StartCoroutine(HangUpPhoneRoutine());
        }
    }

    private void PlayPhonePickupSound(bool playConversationImmediately)
    {
        audioSource.Stop();

        if (playConversationImmediately)
        {
            AudioManager.Instance.PlaySFXPitch("sfx_phonepickup");
            PlayConversationAudio();
        }
        else
        {
            DisableAudioEffects();
            AudioManager.Instance.PlaySFXFromSource("sfx_phonepickup", audioSource);
            StartCoroutine(PlayRandomConversationWithDelay());
        }
    }

    private IEnumerator PlayRandomConversationWithDelay()
    {
        yield return new WaitForSeconds(1f);
        EnableAudioEffects();// 1 second delay before deciding to play the conversation clip
        if (Random.value < 1.0f) // 50% chance to play a conversation clip
        {
            PlayConversationAudio();
            yield return new WaitForSeconds(audioSource.clip.length); // Wait for the conversation clip to finish
        }
        StartCoroutine(HangUpPhoneRoutine());
    }

    private void PlayConversationAudio()
    {
        int conversationClipIndex;
        do
        {
            conversationClipIndex = Random.Range(0, phoneConversationClips.Length);
        } while (conversationClipIndex == lastConversationClipIndex); // Ensure it's not the same clip as last time

        lastConversationClipIndex = conversationClipIndex;
        audioSource.clip = phoneConversationClips[conversationClipIndex];
        audioSource.loop = false; // Ensure the conversation doesn't loop
        audioSource.volume = 0.2f;
        EnableAudioEffects(); // Enable audio effects for the conversation
        audioSource.Play();
        StartCoroutine(CheckIfConversationAudioFinished());
    }

    private IEnumerator CheckIfConversationAudioFinished()
    {
        yield return new WaitForSeconds(audioSource.clip.length);
        if (isPickedUp)
        {
            StartCoroutine(HangUpPhoneRoutine());
        }
        else
        {
            ResetPhone();
        }
    }

    private IEnumerator HangUpPhoneRoutine()
    {
        isPickedUp = false;
        audioSource.Stop();
        DisableAudioEffects();
        AudioManager.Instance.PlaySFXFromSource("sfx_phonehangup", audioSource);
        Debug.Log("Phone hung up!");
        // Add any additional logic for hanging up the phone
        phoneCollider.enabled = false;
        // Wait for the hang-up sound to finish playing
        yield return new WaitForSeconds(audioSource.clip.length);

// Disable the collider when the phone is hung up
        ResetPhone();
    }

    private void ResetPhone()
    {
        StopRinging();
        EnableAudioEffects();
        StopAllCoroutines();
        StartCoroutine(RingPhoneRandomly());
    }

    public string GetInteractText()
    {
        if (isRinging)
        {
            return "Pick up";
        }
        else if (isPickedUp)
        {
            return "Hang up";
        }
        else
        {
            return string.Empty;
        }
    }

    public bool IsRinging()
    {
        return isRinging;
    }
}
