using System;
using UnityEngine;

namespace Castaway.Crafting
{
    /// <summary>
    /// One inventory stack. ItemData references are used at runtime; save files
    /// serialise the stable item id instead.
    /// </summary>
    [Serializable]
    public class ItemStack
    {
        public ItemData item;
        public int amount;
        public float durability = -1f;

        public ItemStack()
        {
        }

        public ItemStack(ItemData item, int amount)
        {
            this.item = item;
            this.amount = amount;
            this.durability = item != null && item.durability > 0f ? item.durability : -1f;
        }

        public bool IsEmpty
        {
            get { return item == null || amount <= 0; }
        }

        public int SpaceLeft
        {
            get
            {
                if (IsEmpty)
                {
                    return 0;
                }
                return Mathf.Max(0, item.maxStack - amount);
            }
        }

        public ItemStack Clone()
        {
            return new ItemStack(item, amount) { durability = durability };
        }

        public void Clear()
        {
            item = null;
            amount = 0;
            durability = -1f;
        }
    }
}
