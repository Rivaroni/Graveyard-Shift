using UnityEngine;
using System.Collections;
using EvolveGames;

public class EndQuestManager : MonoBehaviour
{
    public GameObject endTrigger;
    public GameObject escapedTrigger;

    public DoorController door1;
    public DoorController door2;

    public GameObject lockNChains;
    public Transform slasherEscapeSpawnPoint; // Reference to the slasher escape spawn point

    private TaskInteraction endTaskInteraction;
    private SlasherManager slasherManager; // Reference to the SlasherManager
    private PhoneManager phoneManager; // Reference to the PhoneManager
    public PlayerController playerController; // Reference to the PlayerController

    void Start()
    {
        endTrigger.SetActive(false);
        escapedTrigger.SetActive(false);

        endTaskInteraction = endTrigger.GetComponent<TaskInteraction>();
        if (endTaskInteraction != null)
        {
            endTaskInteraction.SetOnCompleteAction(OnEndTaskComplete);
            endTaskInteraction.OnInteractionStart += CloseSpecifiedDoors;
        }

        slasherManager = FindObjectOfType<SlasherManager>();
        phoneManager = FindObjectOfType<PhoneManager>(); // Initialize phoneManager reference
    }

    public void EndQuestTriggers()
    {
        if (endTrigger.activeSelf) return;
        endTrigger.SetActive(true);
        ObjectiveManager.UpdateObjectiveText("Lock the main entrance.", true);

        if (endTaskInteraction != null)
        {
            endTaskInteraction.InitializeTask();
        }
    }

    private void OnEndTaskComplete()
    {
        escapedTrigger.SetActive(true);

        CloseSpecifiedDoors();
        lockNChains.SetActive(true);
        AudioManager.Instance.PlayMusic("mus_endchase", 0.8f, false);
        playerController.staminaRegen = playerController.staminaRegen * 2.5f;
        playerController.sprintDrain = playerController.sprintDrain -= 4.5f;

        StartCoroutine(DisableDoorControllersAfterDelay(0.3f));

        // Spawn the slasher to chase the player immediately
        if (slasherManager != null && slasherEscapeSpawnPoint != null)
        {
            slasherManager.SpawnSlasherForEscape(slasherEscapeSpawnPoint);
        }

        // Stop the phone manager
        if (phoneManager != null)
        {
            phoneManager.StopPhone();
        }

        ObjectiveManager.UpdateObjectiveText("Find the boat mobile and escape.", true);
    }

    private void CloseSpecifiedDoors()
    {
        if (door1 != null)
        {
            door1.CloseDoor();
        }
        if (door2 != null)
        {
            door2.CloseDoor();
        }
    }

    private IEnumerator DisableDoorControllersAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (door1 != null)
        {
            door1.enabled = false;
        }
        if (door2 != null)
        {
            door2.enabled = false;
        }
    }
}
