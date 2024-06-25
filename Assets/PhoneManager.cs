using UnityEngine;
using System.Collections;

public class PhoneManager : MonoBehaviour
{
    public AudioClip phoneRingingClip;
    public AudioClip phoneConversationClip; // Audio clip for the conversation after picking up the phone
    public float ringDuration = 10f; // Duration for which the phone rings
    public float minTimeBetweenRings = 20f; // Minimum time between rings
    public float maxTimeBetweenRings = 60f; // Maximum time between rings

    private AudioSource audioSource;
    private bool isRinging = false;
    private bool isPickedUp = false;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        StartCoroutine(RingPhoneRandomly());
    }

    private IEnumerator RingPhoneRandomly()
    {
        while (true)
        {
            float waitTime = Random.Range(minTimeBetweenRings, maxTimeBetweenRings);
            yield return new WaitForSeconds(waitTime);

            RingPhone();
            yield return new WaitForSeconds(ringDuration);

            if (isRinging)
            {
                StopRinging();
                ResetPhone();
            }
        }
    }

    private void RingPhone()
    {
        isRinging = true;
        isPickedUp = false;
        audioSource.clip = phoneRingingClip;
        audioSource.Play();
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
            PlayConversationAudio();
            Debug.Log("Phone picked up!");
            // Add any additional logic for picking up the phone
        }
        else if (isPickedUp)
        {
            HangUpPhone();
        }
    }

    private void PlayConversationAudio()
    {
        audioSource.clip = phoneConversationClip;
        audioSource.Play();
        StartCoroutine(CheckIfConversationAudioFinished());
    }

    private IEnumerator CheckIfConversationAudioFinished()
    {
        yield return new WaitForSeconds(phoneConversationClip.length);
        if (isPickedUp)
        {
            HangUpPhone();
        }
    }

    private void HangUpPhone()
    {
        isPickedUp = false;
        audioSource.Stop();
        Debug.Log("Phone hung up!");
        // Add any additional logic for hanging up the phone
        ResetPhone();
    }

    private void ResetPhone()
    {
        StopRinging();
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
