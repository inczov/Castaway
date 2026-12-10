using System.Collections.Generic;
using Castaway.Crafting;
using UnityEngine;

namespace Castaway.UI
{
    /// <summary>
    /// Five-slot quick bar. Mirrors hotbar slots and the current selection.
    /// </summary>
    public class HotbarUI : MonoBehaviour
    {
        [SerializeField] private InventorySystem inventory;
        [SerializeField] private List<SlotUI> slots = new List<SlotUI>();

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
                slots[i].SetClickHandler(delegate(int ignored) { inventory.SelectHotbar(index); });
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

        public void Refresh()
        {
            if (inventory == null)
            {
                return;
            }
            for (int i = 0; i < slots.Count; i++)
            {
                slots[i].Bind(inventory.GetHotbarSlot(i), i == inventory.SelectedIndex);
            }
        }
    }
}
