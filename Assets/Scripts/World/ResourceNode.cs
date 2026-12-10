using System;
using System.Collections;
using System.Collections.Generic;
using Castaway.Crafting;
using Castaway.UI;
using UnityEngine;

namespace Castaway.World
{
    public enum ResourceKind
    {
        Tree,
        Rock,
        Ore
    }

    [Serializable]
    public class ResourceDrop
    {
        public ItemData item;
        public int minAmount = 1;
        public int maxAmount = 1;
        [Range(0f, 1f)] public float chance = 1f;
    }

    /// <summary>
    /// Harvestable world resource. Trees need an axe, rocks a pickaxe and ore
    /// nodes a pickaxe. Drops go straight into the player's inventory.
    /// </summary>
    public class ResourceNode : MonoBehaviour
    {
        [SerializeField] private ResourceKind kind = ResourceKind.Tree;
        [SerializeField] private ToolType requiredTool = ToolType.Axe;
        [SerializeField] private float maxHealth = 30f;
        [SerializeField] private List<ResourceDrop> drops = new List<ResourceDrop>();

        private float health;
        private bool depleted;
        private Vector3 baseScale;
        private Coroutine punchRoutine;

        public ResourceKind Kind
        {
            get { return kind; }
        }

        public ToolType RequiredTool
        {
            get { return requiredTool; }
        }

        private void Awake()
        {
            health = maxHealth;
            baseScale = transform.localScale;
        }

        public bool Harvest(ToolType tool, float damage, InventorySystem inventory)
        {
            if (depleted)
            {
                return false;
            }
            if (requiredTool != ToolType.None && tool != requiredTool)
            {
                Notify("Requires " + requiredTool + ".");
                return false;
            }

            health -= Mathf.Max(1f, damage);
            if (punchRoutine != null)
            {
                StopCoroutine(punchRoutine);
            }
            punchRoutine = StartCoroutine(HitPunch());

            if (health <= 0f)
            {
                depleted = true;
                GiveDrops(inventory);
                Destroy(gameObject);
            }
            return true;
        }

        private IEnumerator HitPunch()
        {
            transform.localScale = baseScale * 0.92f;
            yield return new WaitForSeconds(0.06f);
            transform.localScale = baseScale;
            punchRoutine = null;
        }

        private void GiveDrops(InventorySystem inventory)
        {
            if (inventory == null)
            {
                return;
            }
            for (int i = 0; i < drops.Count; i++)
            {
                ResourceDrop drop = drops[i];
                if (drop == null || drop.item == null || UnityEngine.Random.value > drop.chance)
                {
                    continue;
                }
                int amount = UnityEngine.Random.Range(drop.minAmount, drop.maxAmount + 1);
                if (!inventory.AddItem(drop.item, amount))
                {
                    Notify("Inventory full.");
                }
            }
        }

        private void Notify(string message)
        {
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowNotification(message);
            }
        }
    }
}
