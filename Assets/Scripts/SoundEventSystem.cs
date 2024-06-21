using System.Collections.Generic;
using UnityEngine;

public class SoundEventSystem : MonoBehaviour
{
    public static SoundEventSystem Instance { get; private set; }

    public delegate void SoundGeneratedHandler(Vector3 position, float radius, float alertLevel);
    public event SoundGeneratedHandler OnSoundGenerated;

    private List<SoundEvent> debugSoundEvents = new List<SoundEvent>();

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void GenerateSound(Vector3 position, float radius, float alertLevel)
    {
        Collider[] colliders = Physics.OverlapSphere(position, radius);
        foreach (Collider collider in colliders)
        {
            SoundDetectionAI soundDetectionAI = collider.GetComponent<SoundDetectionAI>();
            if (soundDetectionAI != null)
            {
                soundDetectionAI.OnSoundHeard(position, radius, alertLevel);
            }
        }

        debugSoundEvents.Add(new SoundEvent(position, radius, alertLevel));

        // Invoke the event
        OnSoundGenerated?.Invoke(position, radius, alertLevel);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        foreach (var soundEvent in debugSoundEvents)
        {
            Gizmos.DrawWireSphere(soundEvent.Position, soundEvent.Radius);
        }
    }

    private class SoundEvent
    {
        public Vector3 Position { get; }
        public float Radius { get; }
        public float AlertLevel { get; }

        public SoundEvent(Vector3 position, float radius, float alertLevel)
        {
            Position = position;
            Radius = radius;
            AlertLevel = alertLevel;
        }
    }
}
