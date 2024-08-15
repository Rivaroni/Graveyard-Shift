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
        private string[] screamSoundNames;
        private float audioVolume = 0.4f;
        private float screamAudioVolume = 0.2f;
        [SerializeField] private float screamDelay = 0.3f;
        private string lastScreamSoundName = "";
        [SerializeField] private float screamCooldown = .8f; // Cooldown duration for scream sound
        private bool canPlayScream = true;
        private bool isScreamPlaying = false;

        private void Start()
        {
            if (ani == null && GetComponent<Animator>()) ani = GetComponent<Animator>();
            playerHide = GetComponent<PlayerHide>();
            DefiniteHide = false;
            ChangeItemInt = ItemIdInt;
            MaxItems = Items.Length - 1;
            StartCoroutine(ItemChangeObject());

            screamSoundNames = new string[5];
            for (int i = 1; i <= 4; i++)
            {
                screamSoundNames[i] = $"sfx_pscream{i:00}";
            }
        }

        private void Update()
        {
            if (GameManager.gameover || PauseManager.GameIsPaused)
                return;

            if (!playerHide.IsHidden && Input.GetKeyDown(KeyCode.Q))
            {
                ItemIdInt++;
                if (ItemIdInt > MaxItems)
                {
                    ItemIdInt = 0;
                }

                AudioManager.Instance.PlaySFX(showSoundName, audioVolume);
                StartCoroutine(ItemChangeObject());
            }

            if (Input.GetKeyDown(KeyCode.H))
            {
                ItemIdInt = 0;
                if (ani.GetBool("Hide"))
                {
                    Hide(false);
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
        }

        public void Hide(bool hide)
        {
            DefiniteHide = hide;
            ani.SetBool("Hide", hide);

            if (!hide)
            {
                StartCoroutine(ItemChangeObject());
            }
        }

        private void InspectItem()
        {
            if (itemAnimators != null && itemAnimators.Length > 1 && itemAnimators[1] != null)
            {
                itemAnimators[1].SetTrigger("Inspect");
            }

            PlayScreamSound();
        }

        public void PlayScreamSound()
        {
            if (canPlayScream && !isScreamPlaying)
            {
                StartCoroutine(PlayScreamSoundWithDelay());
            }
        }

        private IEnumerator PlayScreamSoundWithDelay()
        {
            isScreamPlaying = true;
            yield return new WaitForSeconds(screamDelay);

            string screamSoundName;
            do
            {
                screamSoundName = screamSoundNames[Random.Range(1, screamSoundNames.Length)];
            } while (screamSoundName == lastScreamSoundName);

            lastScreamSoundName = screamSoundName;
            Debug.Log($"Playing scream sound: {screamSoundName}");
            AudioManager.Instance.PlaySFX(screamSoundName, screamAudioVolume);

            canPlayScream = false;
            yield return new WaitForSeconds(screamCooldown);
            canPlayScream = true;
            isScreamPlaying = false;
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
