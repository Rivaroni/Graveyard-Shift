using UnityEngine;

[RequireComponent(typeof(Collider))] // Ensures a collider is present.
public class PlanktonManager : MonoBehaviour
{
    [Header("Plankton Settings")]
    [Tooltip("Assign the plankton GameObject or prefab here.")]
    public GameObject planktonPrefab;

    private void Start()
    {
        // Make sure the plankton prefab is inactive or not visible at game start.
        // If you're using a prefab, you may not need to do anything here.
        // If it's already in the scene, just disable it:
        if (planktonPrefab != null && planktonPrefab.activeSelf)
        {
            planktonPrefab.SetActive(false);
        }

        // Ensure the collider on this GameObject is set to "Is Trigger" in the Inspector.
        Collider col = GetComponent<Collider>();
        if (col != null && !col.isTrigger)
        {
            Debug.LogWarning($"{gameObject.name} collider should be set to 'Is Trigger' for OnTriggerEnter to work properly.");
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // Check if the object entering the trigger has the "Player" tag
        if (other.CompareTag("Player"))
        {
            // Calculate the direction from this manager to the player
            Vector3 managerPosition = transform.position;
            Vector3 playerPosition = other.transform.position;
            Vector3 directionToPlayer = (playerPosition - managerPosition).normalized;

            // Compare directionToPlayer with this manager's forward vector
            float dotProduct = Vector3.Dot(transform.forward, directionToPlayer);

            // Debug the dot product to see what it is
            Debug.Log($"Dot Product value = {dotProduct}");

            if (dotProduct > 0)
            {
                Debug.Log("Player entered from the FRONT side relative to the manager's forward.");
                SpawnPlankton();
            }
            else
            {
                Debug.Log("Player entered from the BACK side relative to the manager's forward.");
                SpawnPlankton();
            }
        }
    }

    /// <summary>
    /// Spawns (or activates) the plankton based on your setup.
    /// </summary>
    private void SpawnPlankton()
    {
        // If you're using a PREFAB that isn't in the scene yet, you can do:
        if (planktonPrefab != null && !planktonPrefab.activeInHierarchy)
        {

            planktonPrefab.SetActive(true);

            // Option B: If planktonPrefab is a prefab, we need Instantiate:
            // Instantiate(planktonPrefab, spawnPosition, spawnRotation);
        }
        else
        {
            Debug.LogWarning("Plankton prefab not assigned or already active.");
        }
    }
}
