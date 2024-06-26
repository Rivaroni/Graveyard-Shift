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
    private int lastConversationClipIndex = -1;
    private Coroutine conversationCoroutine;

    private float ringTimer = 0f;
    private float waitTimer = 0f;
    private float ringDuration;
    private float waitDuration;
    private bool waitingToRing = true;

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

        ResetPhone();
    }

    void Update()
    {
        if (waitingToRing)
        {
            waitTimer += Time.deltaTime;
            if (waitTimer >= waitDuration)
            {
                StartRinging();
                waitTimer = 0f;
                waitingToRing = false;
            }
        }
        else if (isRinging)
        {
            ringTimer += Time.deltaTime;
            if (ringTimer >= ringDuration)
            {
                StopRinging();
                ringTimer = 0f;
                waitingToRing = true;
                waitDuration = Random.Range(minTimeBetweenRings, maxTimeBetweenRings);

                if (Random.value < convoPercentChance)
                {
                    PlayConversationAudio();
                }
                else
                {
                    ResetPhone();
                }
            }
        }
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

    private void StartRinging()
    {
        isRinging = true;
        isPickedUp = false;
        phoneCollider.enabled = true; // Enable the collider when the phone starts ringing
        ringDuration = Random.Range(minRingDuration, maxRingDuration);
        AudioManager.Instance.PlaySFXFromSource("sfx_phonering", audioSource, 0.5f, 1f, loop: true);
        Debug.Log("Phone is ringing.");
    }

    public void StopRinging()
    {
        isRinging = false;
        audioSource.Stop();
        Debug.Log("Stopped ringing.");
    }

    public void Interact()
    {
        if (isRinging)
        {
            StopRinging();
            isPickedUp = true;
            PlayPhonePickupSound(true); // Always play conversation audio if picked up
            Debug.Log("Phone picked up!");
        }
        else if (isPickedUp)
        {
            if (conversationCoroutine != null)
            {
                StopCoroutine(conversationCoroutine);
                conversationCoroutine = null;
            }
            conversationCoroutine = StartCoroutine(HangUpPhoneRoutine());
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
        yield return new WaitForSeconds(0.5f); // 0.5 second delay before deciding to play the conversation clip
        if (Random.value < convoPercentChance) // 50% chance to play a conversation clip
        {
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
        audioSource.volume = 0.2f;
        EnableAudioEffects(); // Enable audio effects for the conversation
        audioSource.Play();
        Debug.Log("Playing conversation audio: " + audioSource.clip.name);
        if (conversationCoroutine != null)
        {
            StopCoroutine(conversationCoroutine);
        }
        conversationCoroutine = StartCoroutine(CheckIfConversationAudioFinished());
    }


    private IEnumerator CheckIfConversationAudioFinished()
    {
        yield return new WaitForSeconds(audioSource.clip.length);
        StartCoroutine(HangUpPhoneRoutine());
    }

    private IEnumerator HangUpPhoneRoutine()
    {
        isPickedUp = false;
        DisableAudioEffects();
        AudioManager.Instance.PlaySFXFromSource("sfx_phonehangup", audioSource);
        Debug.Log("Phone hung up!");
        // Wait for the hang-up sound to finish playing
        // Add any additional logic for hanging up the phone
        phoneCollider.enabled = false;
        yield return new WaitForSeconds(audioSource.clip.length);


        ResetPhone();
    }

    private void ResetPhone()
    {
        StopRinging();
        EnableAudioEffects();
        waitTimer = 0f;
        waitDuration = Random.Range(minTimeBetweenRings, maxTimeBetweenRings);
        waitingToRing = true;
        isRinging = false;
        isPickedUp = false;
        Debug.Log("Phone reset.");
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
