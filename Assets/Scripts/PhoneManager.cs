using UnityEngine;
using System.Collections;

public class PhoneManager : MonoBehaviour
{
    public AudioClip[] phoneConversationClips;
    public float minRingDuration = 5f;
    public float maxRingDuration = 15f;
    public float minTimeBetweenRings = 20f;
    public float maxTimeBetweenRings = 60f;
    public float convoPercentChancePickup = 0.5f; // Chance for a conversation when picked up
    public float convoPercentChanceRing = 0.5f; // Chance for a conversation when ringing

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

    private bool isPowerOutageActive = false;
    private bool isAudioPaused = false;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        phoneCollider = GetComponent<Collider>();
        phoneCollider.enabled = false;

        distortionFilter = gameObject.AddComponent<AudioDistortionFilter>();
        echoFilter = gameObject.AddComponent<AudioEchoFilter>();
        reverbFilter = gameObject.AddComponent<AudioReverbFilter>();

        ConfigureAudioFilters();

        PowerOutageEventManager.OnPowerOutage += HandlePowerOutage;
        PauseManager.OnGamePaused += HandlePause; // Subscribe to pause event
        StartRingPhoneCoroutine();
    }

    private void OnDestroy()
    {
        PowerOutageEventManager.OnPowerOutage -= HandlePowerOutage;
        PauseManager.OnGamePaused -= HandlePause; // Unsubscribe from pause event
    }

    public void StopPhone()
    {
        StopRinging();
        StopRingPhoneCoroutine();
        audioSource.Stop();
        isCoroutineRunning = false;
        isRinging = false;
        isPickedUp = false;
        phoneCollider.enabled = false;
    }

    private void HandlePowerOutage(bool isOutage)
    {
        isPowerOutageActive = isOutage;
        if (isPowerOutageActive)
        {
            Debug.Log("Power event started stopping ringing");
            StopRinging();
            StopRingPhoneCoroutine();
        }
        else
        {
            Debug.Log("Power event ended starting ringing");
            StartRingPhoneCoroutine();
        }
    }

    private void HandlePause(bool isPaused)
    {
        if (isPaused)
        {
            if (audioSource.isPlaying)
            {
                audioSource.Pause(); // Pause the audio
                isAudioPaused = true;
            }
        }
        else
        {
            if (isAudioPaused)
            {
                audioSource.UnPause(); // Resume the audio
                isAudioPaused = false;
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
        reverbFilter.reverbPreset = AudioReverbPreset.Off;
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
        if (!isCoroutineRunning && !isPowerOutageActive && !PauseManager.GameIsPaused)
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
            yield return new WaitForSeconds(waitTime);

            if (!PauseManager.GameIsPaused)
            {
                RingPhone();
                float ringTime = Random.Range(minRingDuration, maxRingDuration);
                yield return new WaitForSeconds(ringTime);

                if (isRinging && !PauseManager.GameIsPaused)
                {
                    PlayPhonePickupSound(false, convoPercentChanceRing);
                    break;
                }
            }
        }
    }

    private void RingPhone()
    {
        if (!PauseManager.GameIsPaused)
        {
            isRinging = true;
            isPickedUp = false;
            phoneCollider.enabled = true;
            AudioManager.Instance.PlaySFXFromSource("sfx_phonering", audioSource, 0.8f, 1f, loop: true);
        }
    }

    public void StopRinging()
    {
        isRinging = false;
        audioSource.Stop();
    }

    public void Interact()
    {
        if (!PauseManager.GameIsPaused)
        {
            if (isRinging)
            {
                StopRinging();
                isPickedUp = true;
                PlayPhonePickupSound(true, convoPercentChancePickup);
            }
            else if (isPickedUp)
            {
                StopAllCoroutines();
                StartCoroutine(HangUpPhoneRoutine());
            }
        }
    }

    private void PlayPhonePickupSound(bool playConversationImmediately, float chance)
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
            currentCoroutine = StartCoroutine(PlayRandomConversationWithDelay(chance));
        }
    }

    private IEnumerator PlayRandomConversationWithDelay(float chance)
    {
        yield return new WaitForSeconds(0.1f);
        if (Random.value < chance)
        {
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
            conversationClipIndex = 0;
        }
        else
        {
            do
            {
                conversationClipIndex = Random.Range(0, phoneConversationClips.Length);
            } while (conversationClipIndex == lastConversationClipIndex);
        }

        lastConversationClipIndex = conversationClipIndex;
        audioSource.clip = phoneConversationClips[conversationClipIndex];
        audioSource.loop = false;
        audioSource.volume = 0.7f;
        EnableAudioEffects();

        audioSource.Play();
        currentCoroutine = StartCoroutine(CheckIfConversationAudioFinished());
    }

    private IEnumerator CheckIfConversationAudioFinished()
    {
        yield return new WaitForSeconds(audioSource.clip.length + 0.3f);
        currentCoroutine = StartCoroutine(HangUpPhoneRoutine());
    }

    private IEnumerator HangUpPhoneRoutine()
    {
        isPickedUp = false;
        audioSource.Stop();
        DisableAudioEffects();
        AudioManager.Instance.PlaySFXFromSource("sfx_phonehangup", audioSource);

        phoneCollider.enabled = false;
        yield return new WaitForSeconds(audioSource.clip.length);

        ResetPhone();
    }

    private void ResetPhone()
    {
        StopRinging();
        EnableAudioEffects();
        isCoroutineRunning = false;
        phoneCollider.enabled = false;
        isPickedUp = false;
        StopAllCoroutines();
        StartRingPhoneCoroutine();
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
