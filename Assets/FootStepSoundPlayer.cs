using UnityEngine;

public class FootStepSoundPlayer : MonoBehaviour
{
    [SerializeField] private AudioClip[] footstepSounds;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private float minFootPitch = 0.95f;
    [SerializeField] private float maxFootPitch = 1.05f;
    [SerializeField] private float sprintMinFootPitch = 1.05f;
    [SerializeField] private float sprintMaxFootPitch = 1.35f;

    public void PlayFootstepSound(bool isRunning)
    {
        if (footstepSounds.Length > 0 && audioSource != null)
        {
            int clipIndex = Random.Range(0, footstepSounds.Length);
            audioSource.pitch = isRunning ? Random.Range(sprintMinFootPitch, sprintMaxFootPitch) : Random.Range(minFootPitch, maxFootPitch);
            audioSource.PlayOneShot(footstepSounds[clipIndex]);
        }
    }
}
