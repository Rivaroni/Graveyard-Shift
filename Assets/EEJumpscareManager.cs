using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EEJumpscareManager : MonoBehaviour
{
    public GameObject nosferatuEE;
    public Camera mainCam;
    private Animator nosferatuAnim;
    private RectTransform nosferatuRectTransform;
    bool hasNosferatuSpawned = false;
    bool hasNosferatuBeenSeen = false;

    // Start is called before the first frame update
    void Start()
    {
        nosferatuAnim = nosferatuEE.GetComponent<Animator>();
        nosferatuRectTransform = nosferatuEE.GetComponent<RectTransform>();
        hasNosferatuSpawned = false;
    }

    private void Update()
    {
        if (hasNosferatuSpawned && !hasNosferatuBeenSeen)
        {
            if (IsRectTransformVisible(nosferatuRectTransform, mainCam))
            {
                TriggerNosferatuFadeOut();
            }
        }
    }

    public void SpawnNosferatu()
    {
        if (!hasNosferatuSpawned)
        {
            nosferatuEE.SetActive(true); // Ensure the UI element is active
            nosferatuAnim.enabled = true;
            hasNosferatuSpawned = true;
        }
    }

    public void TriggerNosferatuFadeOut()
    {
        if (hasNosferatuSpawned && !hasNosferatuBeenSeen)
        {
            nosferatuAnim.Play("NosferatuFadeOut");
            hasNosferatuBeenSeen = true;
        }
    }

    private bool IsRectTransformVisible(RectTransform rectTransform, Camera camera)
    {
        Vector3[] corners = new Vector3[4];
        rectTransform.GetWorldCorners(corners);

        foreach (Vector3 corner in corners)
        {
            Vector3 viewportPoint = camera.WorldToViewportPoint(corner);
            if (viewportPoint.x >= 0 && viewportPoint.x <= 1 && viewportPoint.y >= 0 && viewportPoint.y <= 1 && viewportPoint.z > 0)
            {
                return true;
            }
        }
        return false;
    }
}
