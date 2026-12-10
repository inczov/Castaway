using System;
using System.Collections.Generic;
using Castaway.Core;
using Castaway.Crafting;
using Castaway.UI;
using UnityEngine;

namespace Castaway.Raft
{
    [Serializable]
    public class ChestSaveData
    {
        public List<InventorySlotSave> slots = new List<InventorySlotSave>();
    }

    /// <summary>
    /// 20 slot storage container placed on the raft. Contents are serialised
    /// into the raft grid JSON so they survive save/load.
    /// </summary>
    public class StorageChest : MonoBehaviour, IInteractable, IStructureState
    {
        public const int Capacity = 20;

        [SerializeField] private List<ItemStack> slots = new List<ItemStack>();

        public IReadOnlyList<ItemStack> Slots
        {
            get { return slots; }
        }

        private void Awake()
        {
            EnsureSlots();
        }

        private void EnsureSlots()
        {
            while (slots.Count < Capacity)
            {
                slots.Add(new ItemStack());
            }
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] == null)
                {
                    slots[i] = new ItemStack();
                }
            }
        }

        public string GetInteractionPrompt(GameObject interactor)
        {
            return "[E] Open chest";
        }

        public bool CanInteract(GameObject interactor)
        {
            return true;
        }

        public void Interact(GameObject interactor)
        {
            if (UIManager.Instance != null)
            {
                UIManager.Instance.OpenChest(this);
            }
        }

        public bool AddItem(ItemData item, int amount)
        {
            if (item == null || amount <= 0)
            {
                return false;
            }
            EnsureSlots();
            int remaining = amount;
            for (int i = 0; i < slots.Count && remaining > 0; i++)
            {
                ItemStack stack = slots[i];
                if (!stack.IsEmpty && stack.item == item && stack.amount < item.maxStack)
                {
                    int moved = Mathf.Min(remaining, item.maxStack - stack.amount);
                    stack.amount += moved;
                    remaining -= moved;
                }
            }
            for (int i = 0; i < slots.Count && remaining > 0; i++)
            {
                ItemStack stack = slots[i];
                if (stack.IsEmpty)
                {
                    int moved = Mathf.Min(remaining, item.maxStack);
                    stack.item = item;
                    stack.amount = moved;
                    remaining -= moved;
                }
            }
            return remaining < amount;
        }

        public void Withdraw(int chestIndex, InventorySystem inventory)
        {
            if (inventory == null || chestIndex < 0 || chestIndex >= slots.Count)
            {
                return;
            }
            ItemStack stack = slots[chestIndex];
            if (stack.IsEmpty)
            {
                return;
            }
            if (inventory.AddItem(stack.item, stack.amount))
            {
                stack.Clear();
            }
        }

        public void Deposit(int inventoryIndex, InventorySystem inventory)
        {
            if (inventory == null)
            {
                return;
            }
            ItemStack stack = inventory.GetInventorySlot(inventoryIndex);
            if (stack == null || stack.IsEmpty)
            {
                return;
            }
            if (AddItem(stack.item, stack.amount))
            {
                stack.Clear();
            }
        }

        public string CaptureState()
        {
            ChestSaveData data = new ChestSaveData();
            for (int i = 0; i < slots.Count; i++)
            {
                ItemStack stack = slots[i];
                data.slots.Add(stack == null || stack.IsEmpty
                    ? new InventorySlotSave()
                    : new InventorySlotSave { itemId = stack.item.itemId, amount = stack.amount });
            }
            return JsonUtility.ToJson(data);
        }

        public void ApplyState(string state)
        {
            if (string.IsNullOrEmpty(state) || GameManager.Instance == null || GameManager.Instance.Database == null)
            {
                return;
            }
            ChestSaveData data = JsonUtility.FromJson<ChestSaveData>(state);
            if (data == null || data.slots == null)
            {
                return;
            }
            EnsureSlots();
            for (int i = 0; i < slots.Count; i++)
            {
                slots[i].Clear();
                if (i >= data.slots.Count || data.slots[i] == null || string.IsNullOrEmpty(data.slots[i].itemId))
                {
                    continue;
                }
                ItemData item = GameManager.Instance.Database.FindItem(data.slots[i].itemId);
                if (item != null)
                {
                    slots[i].item = item;
                    slots[i].amount = data.slots[i].amount;
                }
            }
        }
    }
}
