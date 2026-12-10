using System;
using Castaway.Crafting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Castaway.UI
{
    /// <summary>
    /// Rust-style inventory slot: click to select/swap, shift-click quick move,
    /// right-click splits a stack, drag &amp; drop swaps or merges stacks.
    /// </summary>
    public class SlotUI : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler, IPointerClickHandler
    {
        [SerializeField] private Image icon;
        [SerializeField] private Text amountText;
        [SerializeField] private Image highlight;
        [SerializeField] private Button button;

        private static SlotUI dragging;
        private static GameObject dragGhost;
        private InventorySystem inventory;
        private Action<int> clickHandler;
        private bool hotbarSlot;
        private bool dragEnabled = true;

        public int Index { get; private set; }

        private void Awake()
        {
            if (button == null)
            {
                button = GetComponent<Button>();
            }
            if (button != null)
            {
                button.onClick.AddListener(HandleClick);
            }
        }

        private void OnDestroy()
        {
            if (button != null)
            {
                button.onClick.RemoveListener(HandleClick);
            }
            if (dragGhost != null)
            {
                Destroy(dragGhost);
                dragGhost = null;
            }
        }

        public void SetIndex(int index)
        {
            Index = index;
        }

        public void SetSlotKind(bool isHotbar, bool allowDrag = true)
        {
            hotbarSlot = isHotbar;
            dragEnabled = allowDrag;
        }

        public void SetClickHandler(Action<int> handler)
        {
            clickHandler = handler;
        }

        public void Bind(ItemStack stack, bool selected)
        {
            bool hasItem = stack != null && !stack.IsEmpty;
            if (icon != null)
            {
                icon.enabled = hasItem && stack.item.icon != null;
                if (icon.enabled)
                {
                    icon.sprite = stack.item.icon;
                    icon.color = Color.white;
                }
            }
            if (amountText != null)
            {
                amountText.text = hasItem && stack.amount > 1 ? stack.amount.ToString() : string.Empty;
            }
            if (highlight != null)
            {
                highlight.enabled = selected;
            }
        }

        private InventorySystem Inventory
        {
            get
            {
                if (inventory == null)
                {
                    inventory = FindFirstObjectByType<InventorySystem>();
                }
                return inventory;
            }
        }

        private ItemStack Stack
        {
            get
            {
                InventorySystem inv = Inventory;
                if (inv == null)
                {
                    return null;
                }
                return hotbarSlot ? inv.GetHotbarSlot(Index) : inv.GetInventorySlot(Index);
            }
        }

        private void HandleClick()
        {
            InventorySystem inv = Inventory;
            if (inv == null || clickHandler == null)
            {
                return;
            }
            if (Input.GetKey(KeyCode.LeftShift))
            {
                inv.QuickMove(hotbarSlot, Index);
                return;
            }
            clickHandler(Index);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!dragEnabled || eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }
            ItemStack stack = Stack;
            if (stack == null || stack.IsEmpty || stack.item.icon == null)
            {
                return;
            }
            dragging = this;
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                return;
            }
            dragGhost = new GameObject("Drag Ghost", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            dragGhost.transform.SetParent(canvas.transform, false);
            RectTransform rect = (RectTransform)dragGhost.transform;
            rect.sizeDelta = new Vector2(64f, 64f);
            Image ghostImage = dragGhost.GetComponent<Image>();
            ghostImage.sprite = stack.item.icon;
            ghostImage.raycastTarget = false;
            dragGhost.transform.SetAsLastSibling();
            UpdateGhostPosition(eventData);
            if (icon != null)
            {
                icon.color = new Color(1f, 1f, 1f, 0.35f);
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (dragging == this)
            {
                UpdateGhostPosition(eventData);
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (dragGhost != null)
            {
                Destroy(dragGhost);
                dragGhost = null;
            }
            if (icon != null)
            {
                icon.color = Color.white;
            }
            if (dragging == this)
            {
                dragging = null;
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Right)
            {
                SplitStack();
            }
        }

        private void SplitStack()
        {
            InventorySystem inv = Inventory;
            if (inv == null)
            {
                return;
            }
            ItemStack stack = Stack;
            if (stack == null || stack.IsEmpty || stack.amount <= 1)
            {
                return;
            }
            int count = InventorySystem.HotbarSize;
            if (!hotbarSlot)
            {
                count = inv.InventorySlots.Count;
            }
            for (int i = 0; i < count; i++)
            {
                if (i == Index)
                {
                    continue;
                }
                ItemStack other = hotbarSlot ? inv.GetHotbarSlot(i) : inv.GetInventorySlot(i);
                if (other.IsEmpty)
                {
                    inv.MoveStack(hotbarSlot, Index, hotbarSlot, i, Mathf.Max(1, stack.amount / 2));
                    return;
                }
            }
        }

        public void OnDrop(PointerEventData eventData)
        {
            if (dragging == null || dragging == this || !dragEnabled)
            {
                return;
            }
            InventorySystem inv = Inventory;
            if (inv == null)
            {
                return;
            }
            inv.MoveStack(dragging.hotbarSlot, dragging.Index, hotbarSlot, Index);
            dragging = null;
        }

        private void UpdateGhostPosition(PointerEventData eventData)
        {
            if (dragGhost == null)
            {
                return;
            }
            RectTransform rect = (RectTransform)dragGhost.transform;
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                return;
            }
            Vector2 local;
            RectTransform canvasRect = (RectTransform)canvas.transform;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, eventData.position, eventData.pressEventCamera, out local))
            {
                rect.anchoredPosition = local;
            }
        }
    }
}
