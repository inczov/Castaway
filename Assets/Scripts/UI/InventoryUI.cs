using System.Collections.Generic;
using Castaway.Crafting;
using UnityEngine;
using UnityEngine.UI;

namespace Castaway.UI
{
    /// <summary>
    /// Backpack window. Clicking a backpack slot swaps it with the selected
    /// hotbar slot; the details line shows the selected item.
    /// </summary>
    public class InventoryUI : MonoBehaviour
    {
        [SerializeField] private InventorySystem inventory;
        [SerializeField] private List<SlotUI> slots = new List<SlotUI>();
        [SerializeField] private Text detailsText;

        private void Start()
        {
            if (inventory == null)
            {
                inventory = Object.FindFirstObjectByType<InventorySystem>();
            }
            if (inventory != null)
            {
                inventory.OnInventoryChanged += Refresh;
                inventory.OnSelectedSlotChanged += HandleSelected;
            }
            for (int i = 0; i < slots.Count; i++)
            {
                int index = i;
                slots[i].SetIndex(i);
                slots[i].SetClickHandler(delegate(int ignored) { HandleSlotClicked(index); });
            }
            Refresh();
        }

        private void OnDestroy()
        {
            if (inventory != null)
            {
                inventory.OnInventoryChanged -= Refresh;
                inventory.OnSelectedSlotChanged -= HandleSelected;
            }
        }

        private void HandleSelected(int index)
        {
            Refresh();
        }

        private void HandleSlotClicked(int index)
        {
            if (inventory == null)
            {
                return;
            }
            inventory.SwapInventoryWithHotbar(index, inventory.SelectedIndex);
        }

        public void Refresh()
        {
            if (inventory == null)
            {
                return;
            }
            for (int i = 0; i < slots.Count; i++)
            {
                slots[i].Bind(inventory.GetInventorySlot(i), false);
            }
            ItemStack selected = inventory.SelectedStack;
            if (detailsText != null)
            {
                detailsText.text = selected == null || selected.IsEmpty
                    ? "Nothing selected"
                    : selected.item.displayName + "\n" + selected.item.description;
            }
        }
    }
}
