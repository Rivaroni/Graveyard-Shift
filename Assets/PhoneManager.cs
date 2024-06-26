using UnityEngine;
using System.Collections;

public class PhoneManager : MonoBehaviour
{
    public AudioClip[] phoneConversationClips; // Array of audio clips for conversations after picking up the phone
    public float minRingDuration = 5f; // Minimum duration for which the phone rings
    public float maxRingDuration = 15f; // Maximum duration for which the phone rings
    public float minTimeBetweenRings = 20f; // Minimum time between rings
    public float maxTimeBetweenRings = 60f; // Maximum time between rings
    public float convoPercentChance = 0.5f;

    private AudioSource audioSource;
    private AudioDistortionFilter distortionFilter;
    private AudioEchoFilter echoFilter;
    private AudioReverbFilter reverbFilter;
    private Collider phoneCollider;
    private bool isRinging = false;
    private bool isPickedUp = false;
    private bool isCoroutineRunning = false;
    private Coroutine currentCoroutine = null;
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

        StartRingPhoneCoroutine();
    }

    private void ConfigureAudioFilters()
    {
        // Configure Distortion Filter
        distortionFilter.distortionLevel = 0.5f;

        // Configure Echo Filter
        echoFilter.delay = 20f;
        echoFilter.decayRatio = 0.5f;
        echoFilter.wetMix = 0.3f;
        echoFilter.dryMix = 0.7f;

        // Configure Reverb Filter
        reverbFilter.reverbPreset = AudioReverbPreset.Off; // Turn off reverb
        reverbFilter.dryLevel = -1000;
        reverbFilter.room = -1000;
        reverbFilter.reverbLevel = 0;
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

    private void StartRingPhoneCoroutine()
    {
        if (!isCoroutineRunning)
        {
            isCoroutineRunning = true;
            currentCoroutine = StartCoroutine(RingPhoneRandomly());
        }
    }

    private void StopRingPhoneCoroutine()
    {
        if (currentCoroutine != null)
        {
            StopCoroutine(currentCoroutine);
            isCoroutineRunning = false;
            currentCoroutine = null;
        }
    }

    private IEnumerator RingPhoneRandomly()
    {
        while (true)
        {
            float waitTime = Random.Range(minTimeBetweenRings, maxTimeBetweenRings);
           // Debug.Log("Waiting for " + waitTime + " seconds before ringing.");
            yield return new WaitForSeconds(waitTime);

            RingPhone();
            float ringTime = Random.Range(minRingDuration, maxRingDuration);
          //  Debug.Log("Phone will ring for " + ringTime + " seconds.");
            yield return new WaitForSeconds(ringTime);

            if (isRinging)
            {
                // Play conversation audio with a chance if not picked up
               // Debug.Log("Phone was not picked up, checking if conversation audio should play.");
                PlayPhonePickupSound(false);
                //StopRingPhoneCoroutine();
                break;
            }
        }
    }

    private void RingPhone()
    {
        isRinging = true;
        isPickedUp = false;
        phoneCollider.enabled = true; // Enable the collider when the phone starts ringing
        AudioManager.Instance.PlaySFXFromSource("sfx_phonering", audioSource, 0.5f, 1f, loop: true);
      //  Debug.Log("Phone is ringing.");
    }

    public void StopRinging()
    {
        isRinging = false;
        audioSource.Stop();
      //  Debug.Log("Stopped ringing.");
    }

    public void Interact()
    {
        if (isRinging)
        {
            StopRinging();
            isPickedUp = true;
            PlayPhonePickupSound(true); // Always play conversation audio if picked up
         //   Debug.Log("Phone picked up!");
            // Add any additional logic for picking up the phone
        }
        else if (isPickedUp)
        {
            StopAllCoroutines();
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
            currentCoroutine = StartCoroutine(PlayRandomConversationWithDelay());
        }
    }

    private IEnumerator PlayRandomConversationWithDelay()
    {
        yield return new WaitForSeconds(0.1f); // 0.1 second delay before deciding to play the conversation clip
        if (Random.value < convoPercentChance) // 50% chance to play a conversation clip
        {
            //  Debug.Log("Playing conversation audio after delay.");
            phoneCollider.enabled = false;
            PlayConversationAudio();
        }
        else
        {
            ResetPhone();
        }
    }

    private void PlayConversationAudio()
    {
        int conversationClipIndex;

        if (phoneConversationClips.Length == 1)
        {
            conversationClipIndex = 0; // Use the only available voice line
        }
        else
        {
            do
            {
                conversationClipIndex = Random.Range(0, phoneConversationClips.Length);
            } while (conversationClipIndex == lastConversationClipIndex); // Ensure it's not the same clip as last time
        }

        lastConversationClipIndex = conversationClipIndex;
        audioSource.clip = phoneConversationClips[conversationClipIndex];
        audioSource.loop = false; // Ensure the conversation doesn't loop
        audioSource.volume = 0.3f;
        EnableAudioEffects(); // Enable audio effects for the conversation

        audioSource.rolloffMode = AudioRolloffMode.Logarithmic; // Logarithmic rolloff

        audioSource.Play();
        Debug.Log("Playing conversation audio: " + audioSource.clip.name);
        currentCoroutine = StartCoroutine(CheckIfConversationAudioFinished());
    }

    private IEnumerator CheckIfConversationAudioFinished()
    {
        yield return new WaitForSeconds(audioSource.clip.length + 0.3f);
       // Debug.Log("Conversation audio finished playing.");
        currentCoroutine = StartCoroutine(HangUpPhoneRoutine());
    }

    private IEnumerator HangUpPhoneRoutine()
    {
        audioSource.rolloffMode = AudioRolloffMode.Linear;
        isPickedUp = false;
        audioSource.Stop();
        DisableAudioEffects();
        AudioManager.Instance.PlaySFXFromSource("sfx_phonehangup", audioSource);
//        Debug.Log("Phone hung up!");
        // Wait for the hang-up sound to finish playing
        phoneCollider.enabled = false;
        yield return new WaitForSeconds(audioSource.clip.length);

        // Add any additional logic for hanging up the phone
        // Disable the collider when the phone is hung up
        ResetPhone();
    }

    private void ResetPhone()
    {
        StopRinging();
        EnableAudioEffects();
      //  Debug.Log("Resetting phone and starting ring routine again.");
        isCoroutineRunning = false;
        isPickedUp = false;
        StopAllCoroutines();
        StartRingPhoneCoroutine();
       // Debug.Log("Phone reset.");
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

