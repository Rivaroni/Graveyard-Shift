using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EvolveGames
{
    public class ItemChange : MonoBehaviour
    {
        [Header("Item Change")]
        [SerializeField] public Animator ani;
        [SerializeField, Tooltip("You can add your new item here.")] GameObject[] Items;
        [SerializeField] int ItemIdInt;
        int MaxItems;
        int ChangeItemInt;
        [HideInInspector] public bool DefiniteHide;
        private PlayerHide playerHide;

        [SerializeField, Tooltip("Animators for each item if different from main animator")] Animator[] itemAnimators;

        [Header("Audio")]
        [SerializeField] private string showSoundName = "sfx_papershow";
        [SerializeField] private string hideSoundName = "sfx_paperaway";
        private string[] screamSoundNames; // Array to hold scream sound effect names
        private float audioVolume = 0.1f;
        private float screamAudioVolume = 0.05f;
        [SerializeField] private float screamDelay = 0.3f; // Delay before playing scream sound
        private string lastScreamSoundName = ""; // To keep track of the last scream sound

        private void Start()
        {
            if (ani == null && GetComponent<Animator>()) ani = GetComponent<Animator>();
            playerHide = GetComponent<PlayerHide>();
            DefiniteHide = false;
            ChangeItemInt = ItemIdInt;
            MaxItems = Items.Length - 1;
            StartCoroutine(ItemChangeObject());

            // Initialize the scream sound names array dynamically
            screamSoundNames = new string[5];
            for (int i = 1; i <= 4; i++)
            {
                screamSoundNames[i] = $"sfx_pscream{i:00}";
            }
        }

        private void Update()
        {
            if (!playerHide.IsHidden && Input.GetKeyDown(KeyCode.Q))
            {
                ItemIdInt++;
                if (ItemIdInt > MaxItems)
                {
                    ItemIdInt = 0;
                }

                AudioManager.Instance.PlaySFX(showSoundName, audioVolume);
            }

            if (Input.GetKeyDown(KeyCode.H))
            {
                ItemIdInt = 0;
                if (ani.GetBool("Hide"))
                {
                    Hide(false);

                    AudioManager.Instance.PlaySFX(hideSoundName, audioVolume);
                }
                else
                {
                    Hide(true);
                }
            }

            if (Input.GetKeyDown(KeyCode.I) && ItemIdInt == 1)
            {
                InspectItem();
            }

            if (ItemIdInt != ChangeItemInt)
            {
                ChangeItemInt = ItemIdInt;
                StartCoroutine(ItemChangeObject());
            }
        }

        public void Hide(bool Hide)
        {
            DefiniteHide = Hide;
            ani.SetBool("Hide", Hide);
        }

        private void InspectItem()
        {
            if (itemAnimators != null && itemAnimators.Length > 1 && itemAnimators[1] != null)
            {
                itemAnimators[1].SetTrigger("Inspect");
            }

            // Play a random scream sound effect after a delay
            StartCoroutine(PlayScreamSoundWithDelay());
        }

        private IEnumerator PlayScreamSoundWithDelay()
        {
            yield return new WaitForSeconds(screamDelay);

            string screamSoundName;
            do
            {
                screamSoundName = screamSoundNames[Random.Range(1, screamSoundNames.Length)];
            } while (screamSoundName == lastScreamSoundName);

            lastScreamSoundName = screamSoundName;
            Debug.Log($"Playing scream sound: {screamSoundName}");
            AudioManager.Instance.PlaySFX(screamSoundName, screamAudioVolume);
        }

        IEnumerator ItemChangeObject()
        {
            if (!DefiniteHide) ani.SetBool("Hide", true);
            yield return new WaitForSeconds(0.3f);
            for (int i = 0; i < (MaxItems + 1); i++)
            {
                Items[i].SetActive(false);
            }
            Items[ItemIdInt].SetActive(true);

            if (!DefiniteHide) ani.SetBool("Hide", false);
        }
    }
}
