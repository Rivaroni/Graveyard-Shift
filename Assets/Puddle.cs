using UnityEngine;
using UnityEngine.UI;

public class Puddle : MonoBehaviour
{
    public int clicksToClean = 10;
    public float timeToDecrease = 0.5f;
    private int currentClicks = 0;
    private bool isCleaning = false;
    private float currentTime = 0f;

    public Slider radialProgressBar;
    private Transform playerCamera;

    void Start()
    {
        if (radialProgressBar != null)
        {
            radialProgressBar.value = 0;
            radialProgressBar.gameObject.SetActive(false); // Hide initially
        }
    }

    void Update()
    {
        if (isCleaning)
        {
            // Make the progress bar face the camera without tilting down
            Vector3 direction = playerCamera.position - radialProgressBar.transform.position;
            direction.y = 0; // Keep only the horizontal direction
            radialProgressBar.transform.rotation = Quaternion.LookRotation(-direction);

            if (Input.GetKeyDown(KeyCode.E))
            {
                currentClicks++;
                UpdateProgressBar();

                if (currentClicks >= clicksToClean)
                {
                    CleanPuddle();
                }
            }

            currentTime += Time.deltaTime;
            if (currentTime >= timeToDecrease)
            {
                currentTime = 0f;
                currentClicks = Mathf.Max(0, currentClicks - 1);
                UpdateProgressBar();
            }
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerCamera = other.GetComponentInChildren<Camera>().transform;
            isCleaning = true;
            if (radialProgressBar != null)
            {
                radialProgressBar.gameObject.SetActive(true); // Show the progress bar
            }
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isCleaning = false;
            if (radialProgressBar != null)
            {
                radialProgressBar.gameObject.SetActive(false); // Hide the progress bar
            }
        }
    }

    void UpdateProgressBar()
    {
        if (radialProgressBar != null)
        {
            radialProgressBar.value = (float)currentClicks / clicksToClean;
        }
    }

    void CleanPuddle()
    {
        // Play mopping sound
        // Instantiate mopping effect
        Destroy(gameObject);
    }
}