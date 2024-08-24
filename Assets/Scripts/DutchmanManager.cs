using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using EZCameraShake; // Ensure you have the EZ Camera Shake plugin imported

public class DutchmanManager : MonoBehaviour
{
    public GameObject dutchman; // Reference to the Dutchman game object
    public Transform player; // Reference to the player's transform
    public CameraShaker targetCameraShaker; // Reference to the specific CameraShaker instance you want to use
    public float followSpeed = 5f; // Speed at which the DutchmanManager follows the player
    public float forwardSpeed = 10f; // Speed at which the DutchmanManager moves forward after reaching the player
    public float forwardDuration = 3f; // Duration the DutchmanManager continues moving forward after reaching the player
    public float shakeMagnitude = 10f; // Magnitude for the camera shake
    public float shakeRoughness = 20f; // Roughness for the camera shake
    public float shakeFadeInTime = 0.05f; // Time to fade in the shake effect
    public float shakeFadeOutTime = 0.1f; // Time over which the shake fades out

    public bool hasDutchmanEventOccurred = false; // Ensures the EE only happens once per game
    private Animator anim;
    private AudioSource audioSource;
    private CameraShakeInstance shakeInstance;

    private void Start()
    {
        dutchman.SetActive(false);
        anim = GetComponent<Animator>();
        audioSource = GetComponent<AudioSource>();
        anim.enabled = false;
        hasDutchmanEventOccurred = false;
        targetCameraShaker.enabled = false;
    }

    public IEnumerator ActivateDutchman()
    {
     //   Debug.Log("ActivateDutchman started");
        hasDutchmanEventOccurred = true; // Ensure this event only happens once per game
        dutchman.SetActive(true);
        audioSource.enabled = true;

        if (anim != null)
        {
            anim.enabled = true;
            anim.Play("Flying"); // Play the animation explicitly
            Debug.Log("Dutchman animation started.");
        }
        else
        {
            Debug.LogError("Animator is not assigned or found.");
        }

        // Calculate the forward direction before moving towards the player
        Vector3 forwardDirection = (player.position - transform.position).normalized;
        forwardDirection.y = 0; // Ensure the movement stays on the XZ plane

        // Start the camera shake as the Dutchman starts moving towards the player
//        Debug.Log("Starting Camera Shake");
        if (targetCameraShaker != null)
        {
            targetCameraShaker.enabled = true;
            shakeInstance = targetCameraShaker.StartShake(shakeMagnitude, shakeRoughness, shakeFadeInTime);
           // Debug.Log("Shake Instance: " + shakeInstance);
        }
        else
        {
            Debug.LogError("No CameraShaker assigned to targetCameraShaker. Please assign the correct camera shaker.");
        }

        // Move the DutchmanManager (and the Dutchman) directly towards the player on the X and Z axes
        while (Vector3.Distance(new Vector3(transform.position.x, 0, transform.position.z),
                                new Vector3(player.position.x, 0, player.position.z)) > 0.1f)
        {
            Vector3 targetPosition = new Vector3(player.position.x, transform.position.y, player.position.z);
            transform.position = Vector3.MoveTowards(transform.position, targetPosition, followSpeed * Time.deltaTime);
            yield return null;
        }

        // Fade out the camera shake over the fade-out time once the Dutchman reaches the player
        if (shakeInstance != null)
        {
            shakeInstance.StartFadeOut(shakeFadeOutTime);
        }

        // Continue moving forward in the same direction (X and Z) for a few seconds
        float timer = 0f;
        while (timer < forwardDuration)
        {
            transform.position += forwardDirection * forwardSpeed * Time.deltaTime;
            timer += Time.deltaTime;
            yield return null;
        }

        // Deactivate the Dutchman
        dutchman.SetActive(false);

        targetCameraShaker.enabled = false;
    }
}
