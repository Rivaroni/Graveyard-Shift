using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;

public class BusController : MonoBehaviour
{
    public AxisRotator[] wheelAxisRotators;
    public AxisRotator propellorAxisRotator;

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

}
