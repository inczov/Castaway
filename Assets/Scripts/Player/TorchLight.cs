using Castaway.Crafting;
using UnityEngine;

namespace Castaway.Player
{
    /// <summary>A warm portable light that turns on while a torch is selected.</summary>
    public class TorchLight : MonoBehaviour
    {
        [SerializeField] private Light torchLight;
        [SerializeField] private float intensity = 2.2f;
        [SerializeField] private float range = 9f;

        private InventorySystem inventory;

        private void Awake()
        {
            if (torchLight == null)
            {
                torchLight = GetComponent<Light>();
            }
            inventory = FindFirstObjectByType<InventorySystem>();
            if (torchLight != null)
            {
                torchLight.enabled = false;
                torchLight.type = LightType.Point;
                torchLight.color = new Color(1f, 0.72f, 0.38f);
                torchLight.intensity = intensity;
                torchLight.range = range;
                torchLight.shadows = LightShadows.None;
            }
        }

        private void Update()
        {
            if (torchLight == null)
            {
                return;
            }
            if (inventory == null)
            {
                inventory = FindFirstObjectByType<InventorySystem>();
            }
            ItemStack stack = inventory != null ? inventory.SelectedStack : null;
            bool holdingTorch = stack != null && !stack.IsEmpty && stack.item != null
                && string.Equals(stack.item.itemId, "torch", System.StringComparison.OrdinalIgnoreCase);
            torchLight.enabled = holdingTorch;
            if (holdingTorch)
            {
                torchLight.intensity = intensity * (0.9f + Mathf.PerlinNoise(Time.time * 3f, 0f) * 0.22f);
            }
        }
    }
}
