using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class YouTubeButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("YouTube Settings")]
    [SerializeField] private string youtubeChannelURL = "https://www.youtube.com/@YourChannelName";
    
    [Header("Button Animation")]
    [SerializeField] private float hoverScale = 1.1f;
    [SerializeField] private float animationSpeed = 5f;
    
    private Button button;
    private Vector3 originalScale;
    private bool isHovering = false;
    
    void Start()
    {
        button = GetComponent<Button>();
        originalScale = transform.localScale;
        
        // Add click listener
        if (button != null)
        {
            button.onClick.AddListener(OpenYouTubeChannel);
        }
        else
        {
            Debug.LogError("No Button component found on " + gameObject.name);
        }
    }
    
    void Update()
    {
        // Smooth scale animation
        if (isHovering)
        {
            transform.localScale = Vector3.Lerp(transform.localScale, originalScale * hoverScale, Time.deltaTime * animationSpeed);
        }
        else
        {
            transform.localScale = Vector3.Lerp(transform.localScale, originalScale, Time.deltaTime * animationSpeed);
        }
    }
    
    public void OpenYouTubeChannel()
    {
        // This opens the URL in the default browser
        Application.OpenURL(youtubeChannelURL);
        
        Debug.Log("Opening YouTube channel: " + youtubeChannelURL);
    }
    
    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovering = true;
        
        // Optional: Change cursor
        Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
    }
    
    public void OnPointerExit(PointerEventData eventData)
    {
        isHovering = false;
    }
    
    void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(OpenYouTubeChannel);
        }
    }
}