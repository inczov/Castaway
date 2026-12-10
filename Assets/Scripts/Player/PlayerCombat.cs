using Castaway.Core;
using Castaway.Crafting;
using Castaway.Enemies;
using Castaway.Raft;
using Castaway.World;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Castaway.Player
{
    /// <summary>
    /// Left-click combat and harvesting. The equipped hotbar item decides the
    /// tool type (axe, pickaxe, spear) and damage.
    /// </summary>
    public class PlayerCombat : MonoBehaviour
    {
        [SerializeField] private float attackRange = 3.6f;
        [SerializeField] private float attackCooldown = 0.45f;
        [SerializeField] private float staminaCost = 6f;
        [SerializeField] private IsometricCamera isometricCamera;
        [SerializeField] private InventorySystem inventory;

        private float cooldown;

        private void Awake()
        {
            if (isometricCamera == null)
            {
                isometricCamera = Object.FindFirstObjectByType<IsometricCamera>();
            }
            if (inventory == null)
            {
                inventory = GetComponent<InventorySystem>();
            }
        }

        private void Update()
        {
            if (cooldown > 0f)
            {
                cooldown -= Time.deltaTime;
            }

            if (!Input.GetMouseButtonDown(0) || cooldown > 0f || Time.timeScale <= 0f)
            {
                return;
            }
            if (IsPointerOverUi())
            {
                return;
            }
            if (BuildingSystem.Instance != null && BuildingSystem.Instance.IsBuildMode)
            {
                return;
            }
            if (RaftController.Instance != null && RaftController.Instance.AtHelm)
            {
                return;
            }

            TryAttack();
        }

        private void TryAttack()
        {
            if (isometricCamera == null)
            {
                return;
            }

            PlayerStats stats = PlayerStats.Instance;
            if (stats != null && !stats.ConsumeStamina(staminaCost))
            {
                return;
            }
            cooldown = attackCooldown;

            Ray ray = isometricCamera.ScreenRay(Input.mousePosition);
            RaycastHit hit;
            if (!RaycastUtility.TryGetClosestHit(ray, 100f, gameObject, out hit))
            {
                return;
            }
            if ((hit.point - transform.position).sqrMagnitude > attackRange * attackRange)
            {
                return;
            }

            ItemStack selected = inventory != null ? inventory.SelectedStack : null;
            ToolType tool = selected != null && !selected.IsEmpty ? selected.item.toolType : ToolType.None;
            float damage = selected != null && !selected.IsEmpty ? Mathf.Max(1f, selected.item.damage) : 3f;

            ResourceNode resource = hit.collider.GetComponentInParent<ResourceNode>();
            if (resource != null)
            {
                if (resource.Harvest(tool, damage, inventory) && inventory != null)
                {
                    inventory.DamageSelected(1f);
                }
                return;
            }

            HealthComponent health = hit.collider.GetComponentInParent<HealthComponent>();
            if (health != null && health.gameObject != gameObject)
            {
                health.TakeDamage(damage, gameObject);
                if (inventory != null)
                {
                    inventory.DamageSelected(1f);
                }
            }
        }

        private bool IsPointerOverUi()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }
    }
}
