using UnityEngine;
using TMPro;
using Unity.VisualScripting;

public class FPSDisplayUI : MonoBehaviour
{
    [SerializeField] private KeyCode toggleKey = KeyCode.P; // Key to toggle FPS display
    [SerializeField] private TextMeshProUGUI fpsText;      // Reference to the TextMeshProUGUI component

    private bool isDisplayingFPS = false;
    private float deltaTime = 0.0f;

    void Start()
    {
        fpsText.gameObject.SetActive(false);   
    }

    void Update()
    {
        // Listen for the toggle key press
        if (Input.GetKeyDown(toggleKey))
        {
            isDisplayingFPS = !isDisplayingFPS;
            if (fpsText != null)
            {
                fpsText.gameObject.SetActive(isDisplayingFPS);
            }
        }

        if (isDisplayingFPS)
        {
            // Calculate deltaTime for FPS
            deltaTime += (Time.unscaledDeltaTime - deltaTime) * 0.1f;
            float fps = 1.0f / deltaTime;
            fpsText.text = string.Format("FPS: {0:0.}", fps);
        }
    }
}
