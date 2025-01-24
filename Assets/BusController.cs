using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;

public class BusController : MonoBehaviour
{
    public AxisRotator[] wheelAxisRotators;
    public AxisRotator propellorAxisRotator;
    public AudioSource busAudioSource;

    public void StartPropellor()
    {
        propellorAxisRotator.StartRotation();
    }
    
    public void StartWheels()
    {
        foreach (AxisRotator axisRotator in wheelAxisRotators)
        {
            axisRotator.StartRotation();
        }
    }

    public void StopWheels()
    {
        foreach (AxisRotator axisRotator in wheelAxisRotators)
        {
            axisRotator.StopRotation();
        }
    }

    public void PlayBusStopSFX()
    {
        AudioManager.Instance.PlaySFXFromSource("sfx_busstop", busAudioSource, .4f);
    }

    public void PlayBusLeaveSFX()
    {
        AudioManager.Instance.PlaySFXFromSource("sfx_busleave", busAudioSource, .7f);
    }

    public void PlayPlayerVoiceLine()
    {
        AudioManager.Instance.PlaySFX("sfx_pintro", .2f);
    }

}
