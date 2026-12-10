using System;
using System.Collections.Generic;
using Castaway.Crafting;
using UnityEngine;

namespace Castaway.Crafting
{
    [Serializable]
    public class InventorySlotSave
    {
        public string itemId;
        public int amount;
        public float durability = -1f;
    }

    [Serializable]
    public class InventorySaveData
    {
        public List<InventorySlotSave> inventory = new List<InventorySlotSave>();
        public List<InventorySlotSave> hotbar = new List<InventorySlotSave>();
        public int selected;
    }

    /// <summary>
    /// 20 backpack slots plus a 5 slot hotbar. Items are stacked by ItemData and
    /// the selected hotbar slot drives combat, building and consumables.
    /// </summary>
    public class InventorySystem : MonoBehaviour
    {
        public const int InventorySize = 20;
        public const int HotbarSize = 5;

        [Serializable]
        public class StarterItem
        {
            public ItemData item;
            public int amount = 1;
            // -1 = normal backpack grant, 0..4 = force into that hotbar slot.
            public int hotbarSlot = -1;
        }

        [SerializeField] private List<ItemStack> inventorySlots = new List<ItemStack>();
        [SerializeField] private List<ItemStack> hotbarSlots = new List<ItemStack>();
        [SerializeField] private List<StarterItem> starterItems = new List<StarterItem>();

        public event Action OnInventoryChanged;
        public event Action<int> OnSelectedSlotChanged;

        public int SelectedIndex { get; private set; }

        public ItemStack SelectedStack
        {
            get
            {
                if (SelectedIndex < 0 || SelectedIndex >= hotbarSlots.Count)
                {
                    return null;
                }
                return hotbarSlots[SelectedIndex];
            }
        }

        public IReadOnlyList<ItemStack> InventorySlots
        {
            get { return inventorySlots; }
        }

        public IReadOnlyList<ItemStack> HotbarSlots
        {
            get { return hotbarSlots; }
        }

        private void Awake()
        {
            EnsureSizes();
            GrantStarterItems();
        }

        private void GrantStarterItems()
        {
            for (int i = 0; i < starterItems.Count; i++)
            {
                StarterItem starter = starterItems[i];
                if (starter != null && starter.item != null && starter.amount > 0)
                {
                    if (starter.hotbarSlot >= 0 && starter.hotbarSlot < HotbarSize)
                    {
                        hotbarSlots[starter.hotbarSlot] = new ItemStack(starter.item, starter.amount);
                    }
                    else
                    {
                        AddItem(starter.item, starter.amount);
                    }
                }
            }
        }

        private void Update()
        {
            for (int i = 0; i < HotbarSize; i++)
            {
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i)))
                {
                    SelectHotbar(i);
                }
            }

            if (Input.GetKeyDown(KeyCode.F))
            {
                UseSelected(gameObject);
            }
        }

        private void EnsureSizes()
        {
            while (inventorySlots.Count < InventorySize)
            {
                inventorySlots.Add(new ItemStack());
            }
            while (hotbarSlots.Count < HotbarSize)
            {
                hotbarSlots.Add(new ItemStack());
            }
            for (int i = 0; i < inventorySlots.Count; i++)
            {
                if (inventorySlots[i] == null)
                {
                    inventorySlots[i] = new ItemStack();
                }
            }
            for (int i = 0; i < hotbarSlots.Count; i++)
            {
                if (hotbarSlots[i] == null)
                {
                    hotbarSlots[i] = new ItemStack();
                }
            }
        }

        public bool AddItem(ItemData item, int amount, bool preferHotbar = false)
        {
            if (item == null || amount <= 0)
            {
                return false;
            }

            int remaining = amount;
            if (preferHotbar)
            {
                remaining = AddToSlots(hotbarSlots, item, remaining);
            }
            remaining = AddToSlots(inventorySlots, item, remaining);
            remaining = AddToSlots(hotbarSlots, item, remaining);

            bool added = remaining < amount;
            if (added)
            {
                OnInventoryChanged?.Invoke();
            }
            return added;
        }

        private int AddToSlots(List<ItemStack> slots, ItemData item, int amount)
        {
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
                    stack.durability = item.durability > 0f ? item.durability : -1f;
                    remaining -= moved;
                }
            }
            return remaining;
        }

        public bool RemoveItem(ItemData item, int amount)
        {
            if (item == null || amount <= 0 || CountItem(item) < amount)
            {
                return false;
            }

            int remaining = amount;
            for (int i = 0; i < inventorySlots.Count && remaining > 0; i++)
            {
                ItemStack stack = inventorySlots[i];
                if (!stack.IsEmpty && stack.item == item)
                {
                    int taken = Mathf.Min(remaining, stack.amount);
                    stack.amount -= taken;
                    remaining -= taken;
                    if (stack.amount <= 0)
                    {
                        stack.Clear();
                    }
                }
            }
            for (int i = 0; i < hotbarSlots.Count && remaining > 0; i++)
            {
                ItemStack stack = hotbarSlots[i];
                if (!stack.IsEmpty && stack.item == item)
                {
                    int taken = Mathf.Min(remaining, stack.amount);
                    stack.amount -= taken;
                    remaining -= taken;
                    if (stack.amount <= 0)
                    {
                        stack.Clear();
                    }
                }
            }

            OnInventoryChanged?.Invoke();
            return remaining == 0;
        }

        public int CountItem(ItemData item)
        {
            if (item == null)
            {
                return 0;
            }
            int count = 0;
            for (int i = 0; i < inventorySlots.Count; i++)
            {
                ItemStack stack = inventorySlots[i];
                if (!stack.IsEmpty && stack.item == item)
                {
                    count += stack.amount;
                }
            }
            for (int i = 0; i < hotbarSlots.Count; i++)
            {
                ItemStack stack = hotbarSlots[i];
                if (!stack.IsEmpty && stack.item == item)
                {
                    count += stack.amount;
                }
            }
            return count;
        }

        public void SelectHotbar(int index)
        {
            if (index < 0 || index >= HotbarSize || index == SelectedIndex)
            {
                return;
            }
            SelectedIndex = index;
            OnSelectedSlotChanged?.Invoke(SelectedIndex);
        }

        public ItemStack GetInventorySlot(int index)
        {
            if (index < 0 || index >= inventorySlots.Count)
            {
                return null;
            }
            return inventorySlots[index];
        }

        public ItemStack GetHotbarSlot(int index)
        {
            if (index < 0 || index >= hotbarSlots.Count)
            {
                return null;
            }
            return hotbarSlots[index];
        }

        public void SwapInventoryWithHotbar(int inventoryIndex, int hotbarIndex)
        {
            ItemStack inventoryStack = GetInventorySlot(inventoryIndex);
            ItemStack hotbarStack = GetHotbarSlot(hotbarIndex);
            if (inventoryStack == null || hotbarStack == null)
            {
                return;
            }
            inventorySlots[inventoryIndex] = hotbarStack;
            hotbarSlots[hotbarIndex] = inventoryStack;
            OnInventoryChanged?.Invoke();
        }

        /// <summary>
        /// Rust-style stack movement: same items merge up to max stack,
        /// different items swap whole stacks. amount &lt; 0 moves everything.
        /// </summary>
        public void MoveStack(bool fromHotbar, int fromIndex, bool toHotbar, int toIndex, int amount = -1)
        {
            if (fromHotbar == toHotbar && fromIndex == toIndex)
            {
                return;
            }
            List<ItemStack> source = fromHotbar ? hotbarSlots : inventorySlots;
            List<ItemStack> target = toHotbar ? hotbarSlots : inventorySlots;
            if (fromIndex < 0 || fromIndex >= source.Count || toIndex < 0 || toIndex >= target.Count)
            {
                return;
            }

            ItemStack from = source[fromIndex];
            if (from == null || from.IsEmpty)
            {
                return;
            }
            int moved = amount < 0 ? from.amount : Mathf.Clamp(amount, 1, from.amount);
            ItemStack to = target[toIndex];

            if (to == null || to.IsEmpty)
            {
                target[toIndex] = new ItemStack(from.item, moved) { durability = from.durability };
                from.amount -= moved;
                if (from.amount <= 0)
                {
                    from.Clear();
                }
            }
            else if (to.item == from.item && to.amount < to.item.maxStack)
            {
                int space = to.item.maxStack - to.amount;
                int merge = Mathf.Min(moved, space);
                to.amount += merge;
                from.amount -= merge;
                if (from.amount <= 0)
                {
                    from.Clear();
                }
            }
            else
            {
                source[fromIndex] = to;
                target[toIndex] = from;
            }
            OnInventoryChanged?.Invoke();
        }

        /// <summary>Shift-click quick move between backpack and hotbar.</summary>
        public void QuickMove(bool fromHotbar, int index)
        {
            List<ItemStack> source = fromHotbar ? hotbarSlots : inventorySlots;
            if (index < 0 || index >= source.Count || source[index] == null || source[index].IsEmpty)
            {
                return;
            }
            ItemStack stack = source[index];
            // First try merging with the same item in the other container.
            for (int i = 0; i < (fromHotbar ? inventorySlots.Count : hotbarSlots.Count); i++)
            {
                ItemStack other = fromHotbar ? inventorySlots[i] : hotbarSlots[i];
                if (!other.IsEmpty && other.item == stack.item && other.amount < other.item.maxStack)
                {
                    MoveStack(fromHotbar, index, !fromHotbar, i, stack.amount);
                    return;
                }
            }
            // Then an empty slot.
            for (int i = 0; i < (fromHotbar ? inventorySlots.Count : hotbarSlots.Count); i++)
            {
                ItemStack other = fromHotbar ? inventorySlots[i] : hotbarSlots[i];
                if (other.IsEmpty)
                {
                    MoveStack(fromHotbar, index, !fromHotbar, i, stack.amount);
                    return;
                }
            }
        }

        public bool ConsumeSelected(int amount = 1)
        {
            ItemStack stack = SelectedStack;
            if (stack == null || stack.IsEmpty || stack.amount < amount)
            {
                return false;
            }
            stack.amount -= amount;
            if (stack.amount <= 0)
            {
                stack.Clear();
            }
            OnInventoryChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Wears down the equipped tool. Stacks without durability data are
        /// untouched; a stack at zero durability breaks and the slot clears.
        /// </summary>
        public void DamageSelected(float amount)
        {
            ItemStack stack = SelectedStack;
            if (stack == null || stack.IsEmpty || stack.item == null || stack.item.durability <= 0f || amount <= 0f)
            {
                return;
            }
            if (stack.durability < 0f)
            {
                stack.durability = stack.item.durability;
            }
            stack.durability -= amount;
            if (stack.durability <= 0f)
            {
                stack.Clear();
            }
            OnInventoryChanged?.Invoke();
        }

        public bool UseSelected(GameObject user)
        {
            ItemStack stack = SelectedStack;
            if (stack == null || stack.IsEmpty)
            {
                return false;
            }

            if (stack.item.IsConsumable)
            {
                Castaway.Player.PlayerStats stats = user != null
                    ? user.GetComponent<Castaway.Player.PlayerStats>()
                    : null;
                if (stats != null)
                {
                    stats.RestoreHunger(stack.item.hungerRestore);
                    stats.Heal(stack.item.healthRestore);
                    ConsumeSelected(1);
                    return true;
                }
            }
            return false;
        }

        public InventorySaveData CaptureSave()
        {
            InventorySaveData data = new InventorySaveData();
            data.inventory = Castaway.Core.SaveSystem.CaptureSlots(inventorySlots);
            data.hotbar = Castaway.Core.SaveSystem.CaptureSlots(hotbarSlots);
            data.selected = SelectedIndex;
            return data;
        }

        public void ApplySave(InventorySaveData data, GameDatabase database)
        {
            if (data == null || database == null)
            {
                return;
            }
            EnsureSizes();
            ApplySlots(data.inventory, inventorySlots, database);
            ApplySlots(data.hotbar, hotbarSlots, database);
            SelectedIndex = Mathf.Clamp(data.selected, 0, HotbarSize - 1);
            OnInventoryChanged?.Invoke();
            OnSelectedSlotChanged?.Invoke(SelectedIndex);
        }

        private void ApplySlots(List<InventorySlotSave> saved, List<ItemStack> target, GameDatabase database)
        {
            if (saved == null)
            {
                return;
            }
            for (int i = 0; i < target.Count; i++)
            {
                target[i].Clear();
                if (i >= saved.Count || saved[i] == null || string.IsNullOrEmpty(saved[i].itemId))
                {
                    continue;
                }
                ItemData item = database.FindItem(saved[i].itemId);
                if (item != null && saved[i].amount > 0)
                {
                    target[i].item = item;
                    target[i].amount = saved[i].amount;
                    target[i].durability = saved[i].durability;
                }
            }
        }
    }
}
