using UnityEngine;
using UnityEngine.AI;

public class SlasherFootsteps : MonoBehaviour
{
    public float normalFootstepPitch = 1f;   // Pitch for normal movement
    public float chaseFootstepPitch = 1.2f;  // Pitch for chasing
    public AudioSource footstepSource;       // The AudioSource to play the footstep sounds from

    public NavMeshAgent navMeshAgent;
    public HashSlingingSlasherAI slasherAI;  // Reference to the HashSlingingSlasherAI script
    private int lastFootstepIndex = -1;      // Keep track of the last played footstep sound (7 or 8)

    private void Start()
    {
        if (footstepSource == null)
        {
            Debug.LogError("Footstep AudioSource is not assigned.");
        }

        if (navMeshAgent == null)
        {
            Debug.LogError("NavMeshAgent component not found.");
        }

        if (slasherAI == null)
        {
            Debug.LogError("HashSlingingSlasherAI component not found.");
        }
    }

    public void PlayFootstep()
    {
        // Adjust pitch based on the AI's state
        footstepSource.pitch = slasherAI.IsChasing ? chaseFootstepPitch : normalFootstepPitch;

   //     Debug.Log($"Playing footstep with pitch: {footstepSource.pitch}");

        // Alternate between "Footsteps_Tile_Walk_07" and "Footsteps_Tile_Walk_08"
        int randomFootstepIndex = (lastFootstepIndex == 7) ? 8 : 7;
        lastFootstepIndex = randomFootstepIndex;

        string footstepName = $"Footsteps_Tile_Walk_0{randomFootstepIndex}";

        // Use the AudioManager to play the sound effect from the specified AudioSource
        AudioManager.Instance.PlaySFXOneShotFromSource(footstepName, footstepSource);

//        Debug.Log($"Played footstep sound: {footstepName}");
    }
}
