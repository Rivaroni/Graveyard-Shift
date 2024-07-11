using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EndQuestManager : MonoBehaviour
{
    public GameObject endTrigger;
    public GameObject escapedTrigger;

    void Start()
    {
        endTrigger.SetActive(false);
        escapedTrigger.SetActive(false);
    }

    public void EndQuestTriggers()
    {
        endTrigger.SetActive(true);
        escapedTrigger.SetActive(true);
    }
}
