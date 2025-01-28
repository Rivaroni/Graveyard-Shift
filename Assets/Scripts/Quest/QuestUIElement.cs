using UnityEngine;
using TMPro;

public class QuestUIElement : MonoBehaviour
{
    [Header("UI Fields")]
    public TextMeshProUGUI descriptionText;
    public TextMeshProUGUI progressText;
    public GameObject checkmark;
    public GameObject questImages;

    [Header("Assigned Quest")]
    public Quest assignedQuest;  // The Quest this line is displaying
}
