using UnityEngine;

public class DoorPlanktonSpawner : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Reference to the DoorController script on the same or another GameObject.")]
    public DoorController doorController;

    [Tooltip("Door GameObject whose rotation we check.")]
    public GameObject door;

    [Tooltip("Plankton prefab to spawn or enable.")]
    public GameObject planktonPrefab;

    [Header("Spawn Conditions")]
    [Tooltip("Threshold for negative rotation. We’ll trigger if normalizedY <= this value.")]
    public float negativeAngleThreshold = -45f; 

    private bool hasSpawned = false;

    /// <summary>
    /// Start is called on the frame when a script is enabled just before
    /// any of the Update methods is called the first time.
    /// </summary>
    void Start()
    {
        // Ensure the plankton is initially inactive
        if (planktonPrefab != null)
        {
            planktonPrefab.SetActive(false);
        }
    }

    private void Update()
    {
        // 1) Verify references are assigned
        if (doorController == null)
        {
            Debug.LogWarning("DoorController reference is missing!");
            return;
        }
        if (planktonPrefab == null)
        {
            Debug.LogWarning("PlanktonPrefab reference is missing!");
            return;
        }
        if (door == null)
        {
            Debug.LogWarning("Door GameObject reference is missing!");
            return;
        }

        // 2) If we haven't spawned plankton yet, check if the door is open
        if (!hasSpawned && doorController.IsOpen)
        {
            // Read the local Y-rotation, assuming the door is rotating in local space:
            float localY = door.transform.localEulerAngles.y;

            // Normalize 0..360 -> -180..180
            float normalizedY = (localY > 180f) ? localY - 360f : localY;

            // 3) Check if the door has rotated “far enough” negatively
            //    e.g., from ~0 down to -89 or so.
            if (normalizedY <= negativeAngleThreshold)
            {
                Debug.Log($"[DoorPlanktonSpawner] normalizedY <= {negativeAngleThreshold}, Spawning plankton!");
                SpawnPlankton();
                hasSpawned = true;
            }
            else
            {
                // If it hasn’t yet reached the threshold, we can log that for debugging:
                Debug.Log($"[DoorPlanktonSpawner] Condition not met. normalizedY={normalizedY:F2} > {negativeAngleThreshold}.");
            }
        }
    }

    private void SpawnPlankton()
    {
        // If your plankton prefab is already in the scene but inactive, just enable it
        planktonPrefab.SetActive(true);

        Debug.Log("[DoorPlanktonSpawner] Plankton has been spawned/enabled!");
    }
}
