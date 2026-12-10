using Castaway.Crafting;
using UnityEngine;

namespace Castaway.Player
{
    /// <summary>
    /// First-person viewmodel: a hand plus the currently selected tool or
    /// torch. Built from textured URP primitives so the equipped item is
    /// actually visible in front of the camera instead of only as an icon.
    /// </summary>
    public class FirstPersonHands : MonoBehaviour
    {
        [SerializeField] private Material skinMaterial;
        [SerializeField] private Material woodMaterial;
        [SerializeField] private Material metalMaterial;
        [SerializeField] private Material flameMaterial;

        private Transform viewRoot;
        private GameObject pickaxe;
        private GameObject axe;
        private GameObject torch;
        private Vector3 basePosition = new Vector3(0.42f, -0.42f, 0.85f);
        private InventorySystem inventory;
        private CharacterController controller;

        private void Awake()
        {
            controller = PlayerController.Instance != null
                ? PlayerController.Instance.GetComponent<CharacterController>()
                : null;
            BuildViewmodel();
        }

        private void BuildViewmodel()
        {
            viewRoot = new GameObject("Viewmodel").transform;
            viewRoot.SetParent(transform, false);
            viewRoot.localPosition = basePosition;
            viewRoot.localRotation = Quaternion.Euler(0f, -12f, 0f);
            viewRoot.localScale = Vector3.one * 0.85f;

            Part("Hand", PrimitiveType.Capsule, skinMaterial,
                new Vector3(0f, -0.08f, 0.08f), new Vector3(70f, 0f, -18f), new Vector3(0.09f, 0.16f, 0.09f));
            Part("Forearm", PrimitiveType.Capsule, skinMaterial,
                new Vector3(0.04f, -0.26f, -0.12f), new Vector3(68f, 0f, -22f), new Vector3(0.08f, 0.2f, 0.08f));

            pickaxe = new GameObject("Pickaxe View");
            pickaxe.transform.SetParent(viewRoot, false);
            Part("Handle", PrimitiveType.Cylinder, woodMaterial,
                new Vector3(0f, 0.04f, 0.1f), new Vector3(58f, 0f, -8f), new Vector3(0.022f, 0.34f, 0.022f), pickaxe.transform);
            Part("Head", PrimitiveType.Cube, metalMaterial,
                new Vector3(0f, 0.24f, 0.36f), new Vector3(0f, 0f, 18f), new Vector3(0.42f, 0.06f, 0.07f), pickaxe.transform);

            axe = new GameObject("Axe View");
            axe.transform.SetParent(viewRoot, false);
            Part("Handle", PrimitiveType.Cylinder, woodMaterial,
                new Vector3(0f, 0.04f, 0.1f), new Vector3(58f, 0f, -8f), new Vector3(0.024f, 0.34f, 0.024f), axe.transform);
            Part("Blade", PrimitiveType.Cube, metalMaterial,
                new Vector3(0.1f, 0.25f, 0.33f), new Vector3(0f, 12f, 8f), new Vector3(0.22f, 0.2f, 0.05f), axe.transform);

            torch = new GameObject("Torch View");
            torch.transform.SetParent(viewRoot, false);
            Part("Stick", PrimitiveType.Cylinder, woodMaterial,
                new Vector3(0f, 0.02f, 0.08f), new Vector3(42f, 0f, -6f), new Vector3(0.03f, 0.32f, 0.03f), torch.transform);
            Part("Flame", PrimitiveType.Sphere, flameMaterial,
                new Vector3(0f, 0.16f, 0.42f), Quaternion.identity, Vector3.one * 0.12f, torch.transform);

            pickaxe.SetActive(false);
            axe.SetActive(false);
            torch.SetActive(false);
        }

        private GameObject Part(string name, PrimitiveType type, Material material,
            Vector3 position, Quaternion rotation, Vector3 scale, Transform parent = null)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent != null ? parent : viewRoot, false);
            part.transform.localPosition = position;
            part.transform.localRotation = rotation;
            part.transform.localScale = scale;
            Collider collider = part.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }
            MeshRenderer renderer = part.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            return part;
        }

        private void Part(string name, PrimitiveType type, Material material,
            Vector3 position, Vector3 euler, Vector3 scale, Transform parent = null)
        {
            Part(name, type, material, position, Quaternion.Euler(euler), scale, parent);
        }

        private void Update()
        {
            if (inventory == null)
            {
                inventory = FindFirstObjectByType<InventorySystem>();
            }
            string id = string.Empty;
            ItemStack stack = inventory != null ? inventory.SelectedStack : null;
            if (stack != null && !stack.IsEmpty && stack.item != null)
            {
                id = stack.item.itemId;
            }
            bool hasPickaxe = id == "wooden_pickaxe" || id == "stone_pickaxe";
            bool hasAxe = id == "wooden_axe" || id == "stone_axe";
            bool hasTorch = id == "torch";
            if (pickaxe != null) pickaxe.SetActive(hasPickaxe);
            if (axe != null) axe.SetActive(hasAxe);
            if (torch != null) torch.SetActive(hasTorch);

            float speed = controller != null
                ? new Vector2(controller.velocity.x, controller.velocity.z).magnitude
                : 0f;
            float bob = Mathf.Sin(Time.time * 9f) * Mathf.Clamp01(speed / 4f) * 0.018f;
            if (viewRoot != null)
            {
                Vector3 p = basePosition;
                p.y += bob;
                p.x += Mathf.Sin(Time.time * 4.5f) * 0.006f;
                viewRoot.localPosition = p;
            }
        }
    }
}
