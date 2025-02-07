using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BoatMobileSFX : MonoBehaviour
{
    public AudioSource audioSource;
    public AudioSource boatSource;

    public void PlayCarSqueal()
    {
        if(AudioManager.Instance == null)
        {
            return;
        }
       AudioManager.Instance.PlaySFXFromSourcePitch("sfx_carsqueal00", audioSource, 0.07f);
    }

    public void PlayCarSqueal2()
    {
        if(AudioManager.Instance == null)
        {
            return;
        }
        AudioManager.Instance.PlaySFXFromSourcePitch("sfx_carsqueal01", audioSource,0.07f);
    }

    public void StopAllAudio()
    {
        audioSource.enabled = false;
        boatSource.enabled = false;
    }
}
