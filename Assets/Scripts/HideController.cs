using UnityEngine;
using DG.Tweening;

public class HideController : MonoBehaviour
{
    [SerializeField] private string openText = "Hide";
    [SerializeField] private string closeText = "Exit";
    [SerializeField] private float secondsToClose = 2.0f; // Time in seconds before the door closes automatically
    [SerializeField] private float rotationDuration = 1.0f; // Duration for door rotation
    [SerializeField] private float movementDuration = 1.0f; // Duration for player movement

    public GameObject door;
    public Transform hidePosition; // Add this field to specify the hide position
    public Transform exitSpot; // Add this field to specify the exit position
    public float openRot = 90f, closeRot = 0f;
    public bool opening;
    public Camera playerCamera;
    public float maxInteractAngle = 45f; // Maximum angle to allow interaction

    private Collider playerCollider;
    private EvolveGames.PlayerController playerController; // Reference to the player controller to check sprinting state
    private float originalRotationX;
    private float originalRotationY;
    private AudioSource audioSource;
    public AudioSource playerAudioSource;

    private void Start()
    {
        playerCollider = GameObject.FindWithTag("Player").GetComponent<Collider>();
        playerController = playerCollider.GetComponent<EvolveGames.PlayerController>(); // Assuming the PlayerController script is attached to the player

        audioSource = GetComponent<AudioSource>();

        if (audioSource == null)
        {
            Debug.LogWarning("AudioSource component not found on this GameObject.");
        }
        else
        {
//            Debug.Log("AudioSource component successfully retrieved.");
            // You can now use audioSource
        }

        // Store the initial X and Y rotation values
        originalRotationX = door.transform.localEulerAngles.x;
        originalRotationY = door.transform.localEulerAngles.y;
    }

    public void Interact()
    {
        PlayerHide playerHide = playerCollider.GetComponent<PlayerHide>();
        if (playerHide != null)
        {
            if (opening)
            {
                // Unhide logic
                AudioManager.Instance.PlaySFX("sfx_pmovehide", 0.1f);
                if (audioSource != null)
                {
                    PlayDoorSound("open");
                }
                if(playerAudioSource != null)
                {
                    playerAudioSource.Stop();
                }
                Sequence unhideSequence = DOTween.Sequence();
                unhideSequence.Append(door.transform.DOLocalRotate(new Vector3(originalRotationX, originalRotationY, openRot), rotationDuration))
                            .AppendCallback(() => playerHide.Hide(exitSpot.position)) // Move to exitSpot on unhide
                            .AppendInterval(movementDuration) // Using movementDuration for player movement
                            .Append(door.transform.DOLocalRotate(new Vector3(originalRotationX, originalRotationY, closeRot), rotationDuration))
                            .AppendCallback(() => // Play close sound after the door closes
                            {
                                if (audioSource != null)
                                {
                                    PlayDoorSound("close");
                                }
                            })
                            .OnComplete(() => opening = false);
            }
            else
            {
                // Hide logic
                AudioManager.Instance.PlaySFX("sfx_pmovehide", 0.1f);
                if (audioSource != null)
                {
                    PlayDoorSound("open");
                }
                Sequence hideSequence = DOTween.Sequence();
                hideSequence.Append(door.transform.DOLocalRotate(new Vector3(originalRotationX, originalRotationY, openRot), rotationDuration))
                            .AppendCallback(() => playerHide.Hide(hidePosition.position)) // Move to hidePosition on hide
                            .AppendInterval(secondsToClose)
                            .Append(door.transform.DOLocalRotate(new Vector3(originalRotationX, originalRotationY, closeRot), rotationDuration))
                            .AppendCallback(() => // Play close sound after the door closes
                            {
                                if (audioSource != null)
                                {
                                    PlayDoorSound("close");
                                }
                            
                                if(playerAudioSource != null)
                                {
                                    playerAudioSource.Play();
                                }
                            })
                            .OnComplete(() => opening = true);
            }
        }
    }


    void Update()
    {
        if(PauseManager.GameIsPaused)
        {
            if(playerAudioSource.isPlaying)
            {
                playerAudioSource.Pause();
            }
        }
        else
        {
            if(!playerAudioSource.isPlaying)
            {
                playerAudioSource.UnPause();
            }
        }
    }

    public string GetInteractText()
    {
        return opening ? closeText : openText;
    }

    private void PlayDoorSound(string action)
    {
        AudioSource audioSource = GetComponent<AudioSource>();

        if (audioSource != null)
        {
            string soundName;
            float volume;

            int randomIndex = Random.Range(0, 3); // Assuming there are 3 clips: 00, 01, 02
                soundName = $"sfx_metaldoor{action}0{randomIndex}";
                audioSource.pitch = 1.0f;
                volume = .3f;
                AudioManager.Instance.PlaySFXOneShotFromSource(soundName, audioSource, volume);
        
        }
        else
        {
            Debug.LogError("No AudioSource component found on the GameObject.");
        }
    }

}
