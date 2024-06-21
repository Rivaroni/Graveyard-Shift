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
//        [SerializeField] bool LoopItems = true;
        [SerializeField, Tooltip("You can add your new item here.")] GameObject[] Items;
        [SerializeField] int ItemIdInt;
        int MaxItems;
        int ChangeItemInt;
        [HideInInspector] public bool DefiniteHide;
        private PlayerHide playerHide;

        [SerializeField, Tooltip("Animators for each item if different from main animator")] Animator[] itemAnimators;

        private void Start()
        {
            if (ani == null && GetComponent<Animator>()) ani = GetComponent<Animator>();
            playerHide = GetComponent<PlayerHide>();
            DefiniteHide = false;
            ChangeItemInt = ItemIdInt;
            MaxItems = Items.Length - 1;
            StartCoroutine(ItemChangeObject());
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
            }

            if (Input.GetKeyDown(KeyCode.H))
            {
                ItemIdInt = 0;
                if (ani.GetBool("Hide")) Hide(false);
                else Hide(true);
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
