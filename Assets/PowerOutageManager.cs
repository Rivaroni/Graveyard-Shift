using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PowerOutageEventManager : MonoBehaviour
{
    public GameObject generator; // The generator object
    public GameObject lightswitch; // The lightswitch object
    public Light[] lights; // Array of lights in the scene
    public GameObject[] emissiveObjects;
    public TaskInteraction generatorTask; // Reference to the TaskInteraction script on the generator
    public TaskInteraction lightSwitchTask; // Reference to the TaskInteraction script on the lightswitch

    private Collider generatorCollider;
    private Collider lightswitchCollider;
    private bool isPowerOutageActive = false;

    private void Start()
    {
        generatorCollider = generator.GetComponent<Collider>();
        lightswitchCollider = lightswitch.GetComponent<Collider>();

        generatorTask.SetOnCompleteAction(OnGeneratorTaskComplete);
        lightSwitchTask.SetOnCompleteAction(OnLightSwitchTaskComplete);
        StartPowerOutageEvent(); // Start the event immediately for debugging purposes
    }

    public void StartPowerOutageEvent()
    {
        if (isPowerOutageActive) return;

        isPowerOutageActive = true;
        TurnOffLightsAndEmissiveObjects();
        generatorTask.InitializeTask();
        generatorCollider.enabled = true;
        lightswitchCollider.enabled = false;
        lightSwitchTask.InitializeTask();
    }

    private void TurnOffLightsAndEmissiveObjects()
    {
        foreach (var light in lights)
        {
            light.enabled = false;
        }

        foreach (var emissiveObject in emissiveObjects)
        {
            emissiveObject.SetActive(false);
        }
    }

    private void TurnOnLightsAndEmissiveObjects()
    {
        foreach (var light in lights)
        {
            light.enabled = true;
        }

        foreach (var emissiveObject in emissiveObjects)
        {
            emissiveObject.SetActive(true);
        }
    }

    private void OnGeneratorTaskComplete()
    {
        generatorCollider.enabled = false;
        lightswitchCollider.enabled = true;
        lightSwitchTask.InitializeTask();
    }

    private void OnLightSwitchTaskComplete()
    {
        lightswitchCollider.enabled = false;
        TurnOnLightsAndEmissiveObjects();
        isPowerOutageActive = false;
    }
}
