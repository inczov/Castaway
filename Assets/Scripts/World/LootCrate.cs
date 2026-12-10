using System.Collections;
using System.Collections.Generic;
using Castaway.Core;
using Castaway.Crafting;
using Castaway.UI;
using UnityEngine;

namespace Castaway.World
{
    /// <summary>
    /// One-shot loot crate found on islands. Opens with E, spills resources
    /// into the inventory and removes itself.
    /// </summary>
    public class LootCrate : MonoBehaviour, IInteractable
    {
        [SerializeField] private List<ResourceDrop> loot = new List<ResourceDrop>();
        [SerializeField] private Transform lid;
        [SerializeField] private float openAngle = -65f;

        private bool opened;

        public string GetInteractionPrompt(GameObject interactor)
        {
            return opened ? string.Empty : "[E] Open crate";
        }

        public bool CanInteract(GameObject interactor)
        {
            return !opened;
        }

        public void Interact(GameObject interactor)
        {
            if (opened)
            {
                return;
            }
            opened = true;
            StartCoroutine(OpenRoutine(interactor));
        }

        private IEnumerator OpenRoutine(GameObject interactor)
        {
            InventorySystem inventory = interactor != null ? interactor.GetComponent<InventorySystem>() : null;
            if (inventory != null)
            {
                for (int i = 0; i < loot.Count; i++)
                {
                    ResourceDrop drop = loot[i];
                    if (drop == null || drop.item == null || Random.value > drop.chance)
                    {
                        continue;
                    }
                    int amount = Random.Range(drop.minAmount, drop.maxAmount + 1);
                    inventory.AddItem(drop.item, amount);
                }
            }

            if (lid != null)
            {
                Quaternion start = lid.localRotation;
                Quaternion end = start * Quaternion.Euler(openAngle, 0f, 0f);
                float time = 0f;
                while (time < 0.6f)
                {
                    time += Time.deltaTime;
                    lid.localRotation = Quaternion.Slerp(start, end, time / 0.6f);
                    yield return null;
                }
            }
            else
            {
                yield return new WaitForSeconds(0.4f);
            }

            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowNotification("Crate looted.");
            }
            Destroy(gameObject);
        }
    }
}
