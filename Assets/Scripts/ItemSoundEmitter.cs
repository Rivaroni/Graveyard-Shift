using UnityEngine;

public class ItemSoundEmitter : MonoBehaviour
{
    [Header("Sound Settings")]
    public float dropSoundRadius = 8f;
    public float dropAlertLevel = 1.5f;

    private Rigidbody rb;
    private bool hasBeenThrown = false;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        if (rb.velocity.magnitude > 2f)
        {
            hasBeenThrown = true;
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        if (hasBeenThrown)
        {
            Debug.Log($"Item dropped: Emitting sound at {transform.position} with radius {dropSoundRadius} and alert level {dropAlertLevel}");
            SoundEventSystem.Instance.GenerateSound(transform.position, dropSoundRadius, dropAlertLevel);
            hasBeenThrown = false; // Reset after sound generation
        }
    }
}
