using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro; // TextMeshPro namespace
using DG.Tweening; // DoTween namespace

public class ObjectiveManager : MonoBehaviour
{
    public static ObjectiveManager Instance { get; private set; } // Singleton instance

    public TMP_Text objectiveDescText; // Assign this from the inspector
    public RectTransform objectiveRectTransform; // Assign this from the inspector
    public CanvasGroup objectiveCanvasGroup; // Assign this from the inspector
    public GameObject controls; // Reference to the Controls GameObject
    public GameObject hideText; // Reference to the HideText GameObject

    private Vector2 originalPosition; // Store the original position of the RectTransform
    private Vector2 offScreenPosition; // Store the off-screen position
    private float maxAlpha; // Maximum alpha value of the CanvasGroup
    public string defaultObjText = "Complete all tasks on TO-DOLIST.";
    private bool isFirstHide = true; // Flag to check if this is the first time hiding the text

    public float initialDelay = 1.0f; // Delay before showing the first objective text

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
        }
    }

    // Start is called before the first frame update
    void Start()
    {
        if (objectiveRectTransform != null && objectiveCanvasGroup != null)
        {
            originalPosition = objectiveRectTransform.anchoredPosition;
            offScreenPosition = new Vector2(-objectiveRectTransform.rect.width / 4.5f, originalPosition.y / 4.5f);
            objectiveRectTransform.anchoredPosition = offScreenPosition; // Start with the text off-screen
            maxAlpha = objectiveCanvasGroup.alpha; // Store the initial alpha value as the maximum
            objectiveCanvasGroup.alpha = 0; // Start with the text hidden
            StartCoroutine(StartObjectiveTextWithDelay()); // Start coroutine to show text with delay
        }

        // Ensure Controls and HideText are initially correctly set
        if (controls != null)
        {
            controls.SetActive(true);
        }

        if (hideText != null)
        {
            hideText.SetActive(false);
        }
    }

    private IEnumerator StartObjectiveTextWithDelay()
    {
        yield return new WaitForSeconds(initialDelay);
        AudioManager.Instance.PlaySFX("sfx_questscomplete", 0.5f);
        ShowObjectiveText(); // Slide and fade in after delay
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            ToggleObjectiveText();
        }
    }

    public static void UpdateObjectiveText(string newText, bool forceShow = false)
    {
        if (Instance != null)
        {
            Instance.objectiveDescText.text = newText;
            if (forceShow)
            {
                AudioManager.Instance.PlaySFX("sfx_questscomplete", 0.5f);
                ShowObjectiveText();
            }
        }
    }

    public static void ShowObjectiveText()
    {
        if (Instance != null && Instance.objectiveRectTransform != null && Instance.objectiveCanvasGroup != null)
        {
            // Ensure HideText is shown if Controls is hidden
            if (Instance.hideText != null && Instance.controls != null && !Instance.controls.activeSelf)
            {
                Instance.hideText.SetActive(true);
            }

            Sequence showSequence = DOTween.Sequence();
            showSequence.Append(Instance.objectiveCanvasGroup.DOFade(Instance.maxAlpha, 1.0f).SetEase(Ease.InOutSine)); // Fade in to maxAlpha over 1.0 seconds
            showSequence.Join(Instance.objectiveRectTransform.DOAnchorPos(Instance.originalPosition, 0.7f).SetEase(Ease.OutQuad)); // Slide in over 0.7 seconds with a subtle ease
        }
    }

    public static void HideObjectiveText()
    {
        if (Instance != null && Instance.objectiveRectTransform != null && Instance.objectiveCanvasGroup != null)
        {
            Sequence hideSequence = DOTween.Sequence();
            hideSequence.Append(Instance.objectiveCanvasGroup.DOFade(0, 0.8f).SetEase(Ease.InOutSine)); // Fade out to 0 over 0.8 seconds
            hideSequence.Join(Instance.objectiveRectTransform.DOAnchorPos(Instance.offScreenPosition, 0.7f).SetEase(Ease.InQuad)) // Slide out over 0.7 seconds with a subtle ease
                        .OnComplete(() => {
                            // Hide Controls after the animation completes
                            if (Instance.isFirstHide)
                            {
                                if (Instance.controls != null)
                                {
                                    Instance.controls.SetActive(false);
                                }
                                Instance.isFirstHide = false;
                            }
                        });
        }
    }

    private static void ToggleObjectiveText()
    {
        if (Instance != null && Instance.objectiveRectTransform != null && Instance.objectiveCanvasGroup != null)
        {
            if (Instance.objectiveRectTransform.anchoredPosition == Instance.originalPosition)
            {
                HideObjectiveText();
            }
            else
            {
                ShowObjectiveText();
            }
        }
    }
}
