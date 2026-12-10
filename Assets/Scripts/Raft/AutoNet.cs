using System.Collections.Generic;
using Castaway.Core;
using Castaway.Crafting;
using Castaway.World;
using UnityEngine;

namespace Castaway.Raft
{
    /// <summary>
    /// Fishing net that catches floating debris (and small scrap) while the
    /// raft drifts. Press E to collect everything into the inventory.
    /// </summary>
    public class AutoNet : MonoBehaviour, IInteractable
    {
        [SerializeField] private float catchInterval = 8f;
        [SerializeField] private float catchRadius = 10f;
        [SerializeField] private int maxStored = 20;
        [SerializeField] private List<ItemData> catchableItems = new List<ItemData>();

        private float timer;
        private readonly List<ItemStack> stored = new List<ItemStack>();

        public int StoredCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < stored.Count; i++)
                {
                    count += stored[i].amount;
                }
                return count;
            }
        }

        private void Update()
        {
            if (Time.timeScale <= 0f || WorldMover.Instance == null || WorldMover.Instance.IsHeld)
            {
                return;
            }
            if (RaftController.Instance == null || RaftController.Instance.CurrentSpeed < 0.1f)
            {
                return;
            }

            timer += Time.deltaTime;
            if (timer < catchInterval)
            {
                return;
            }
            timer = 0f;
            TryCatch();
        }

        private void TryCatch()
        {
            if (StoredCount >= maxStored || catchableItems.Count == 0)
            {
                return;
            }

            Collider[] hits = Physics.OverlapSphere(transform.position, catchRadius);
            for (int i = 0; i < hits.Length; i++)
            {
                FloatingDebris debris = hits[i].GetComponentInParent<FloatingDebris>();
                if (debris != null)
                {
                    debris.Catch();
                    AddStored(catchableItems[Random.Range(0, catchableItems.Count)], 1);
                    return;
                }
            }

            // Small scraps are caught even when no large debris is nearby.
            if (Random.value < 0.45f)
            {
                AddStored(catchableItems[Random.Range(0, catchableItems.Count)], 1);
            }
        }

        private void AddStored(ItemData item, int amount)
        {
            if (item == null)
            {
                return;
            }
            for (int i = 0; i < stored.Count; i++)
            {
                if (stored[i].item == item && stored[i].amount < item.maxStack)
                {
                    int moved = Mathf.Min(amount, item.maxStack - stored[i].amount);
                    stored[i].amount += moved;
                    amount -= moved;
                }
            }
            if (amount > 0)
            {
                stored.Add(new ItemStack(item, amount));
            }
        }

        public string GetInteractionPrompt(GameObject interactor)
        {
            return string.Format("[E] Collect net ({0})", StoredCount);
        }

        public bool CanInteract(GameObject interactor)
        {
            return StoredCount > 0;
        }

        public void Interact(GameObject interactor)
        {
            InventorySystem inventory = interactor != null ? interactor.GetComponent<InventorySystem>() : null;
            if (inventory == null)
            {
                return;
            }
            for (int i = stored.Count - 1; i >= 0; i--)
            {
                ItemStack stack = stored[i];
                if (inventory.AddItem(stack.item, stack.amount))
                {
                    stored.RemoveAt(i);
                }
            }
        }
    }
}
