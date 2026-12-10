using System.Collections.Generic;
using Castaway.Crafting;
using Castaway.Raft;
using UnityEngine;
using UnityEngine.UI;

namespace Castaway.UI
{
    /// <summary>
    /// Chest window: click a chest slot to withdraw, use the deposit button to
    /// store the selected hotbar stack.
    /// </summary>
    public class ChestUI : MonoBehaviour
    {
        [SerializeField] private List<SlotUI> slots = new List<SlotUI>();
        [SerializeField] private InventorySystem inventory;
        [SerializeField] private GameObject panel;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button depositButton;

        private StorageChest chest;

        private void Awake()
        {
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(Close);
            }
            if (depositButton != null)
            {
                depositButton.onClick.AddListener(DepositSelected);
            }
        }

        private void Start()
        {
            if (inventory == null)
            {
                inventory = Object.FindFirstObjectByType<InventorySystem>();
            }
            for (int i = 0; i < slots.Count; i++)
            {
                int index = i;
                slots[i].SetIndex(i);
                slots[i].SetClickHandler(delegate(int ignored) { Withdraw(index); });
            }
        }

        public void Open(StorageChest target)
        {
            chest = target;
            if (panel != null)
            {
                panel.SetActive(true);
            }
            Refresh();
        }

        public void Close()
        {
            chest = null;
            if (panel != null)
            {
                panel.SetActive(false);
            }
        }

        private void Withdraw(int index)
        {
            if (chest == null)
            {
                return;
            }
            chest.Withdraw(index, inventory);
            Refresh();
        }

        private void DepositSelected()
        {
            if (chest == null || inventory == null)
            {
                return;
            }
            ItemStack selected = inventory.SelectedStack;
            if (selected == null || selected.IsEmpty)
            {
                return;
            }
            if (chest.AddItem(selected.item, selected.amount))
            {
                inventory.ConsumeSelected(selected.amount);
            }
            Refresh();
        }

        public void Refresh()
        {
            for (int i = 0; i < slots.Count; i++)
            {
                ItemStack stack = chest != null && i < chest.Slots.Count ? chest.Slots[i] : null;
                slots[i].Bind(stack, false);
            }
        }
    }
}
