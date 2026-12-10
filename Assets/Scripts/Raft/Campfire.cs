using System.Collections.Generic;
using System.Globalization;
using Castaway.Core;
using Castaway.Crafting;
using Castaway.UI;
using UnityEngine;

namespace Castaway.Raft
{
    /// <summary>
    /// Fire that burns fuel, lights the raft at night and slows fog shadows
    /// inside its light radius. Also opens campfire cooking recipes.
    /// </summary>
    public class Campfire : MonoBehaviour, IInteractable, IStructureState
    {
        private static readonly List<Campfire> ActiveFires = new List<Campfire>();

        [SerializeField] private Light fireLight;
        [SerializeField] private ParticleSystem flameParticles;
        [SerializeField] private ItemData fuelItem;
        [SerializeField] private float fuel = 60f;
        [SerializeField] private float maxFuel = 120f;
        [SerializeField] private float burnPerSecond = 0.35f;
        [SerializeField] private float lightRadius = 7f;
        [SerializeField] private float fuelPerLog = 25f;

        public float Fuel
        {
            get { return fuel; }
        }

        public bool IsBurning
        {
            get { return fuel > 0f; }
        }

        private void OnEnable()
        {
            if (!ActiveFires.Contains(this))
            {
                ActiveFires.Add(this);
            }
        }

        private void OnDisable()
        {
            ActiveFires.Remove(this);
        }

        private void Awake()
        {
            if (fireLight == null)
            {
                fireLight = GetComponentInChildren<Light>();
            }
            if (flameParticles == null)
            {
                flameParticles = GetComponentInChildren<ParticleSystem>();
            }
        }

        private void Update()
        {
            if (Time.timeScale <= 0f)
            {
                return;
            }

            if (fuel > 0f)
            {
                fuel = Mathf.Max(0f, fuel - burnPerSecond * Time.deltaTime);
            }

            float intensity = fuel > 0f ? Mathf.Lerp(0.6f, 2.4f, Mathf.Clamp01(fuel / maxFuel)) : 0f;
            if (fireLight != null)
            {
                fireLight.enabled = intensity > 0.01f;
                fireLight.intensity = intensity * (0.9f + Mathf.PerlinNoise(Time.time * 4f, 0.3f) * 0.2f);
                fireLight.range = lightRadius;
            }
            if (flameParticles != null)
            {
                if (fuel > 0f && !flameParticles.isPlaying)
                {
                    flameParticles.Play();
                }
                else if (fuel <= 0f && flameParticles.isPlaying)
                {
                    flameParticles.Stop();
                }
            }
        }

        public static bool IsInLight(Vector3 worldPosition)
        {
            for (int i = 0; i < ActiveFires.Count; i++)
            {
                Campfire fire = ActiveFires[i];
                if (fire == null || !fire.IsBurning)
                {
                    continue;
                }
                Vector3 delta = fire.transform.position - worldPosition;
                delta.y = 0f;
                if (delta.sqrMagnitude <= fire.lightRadius * fire.lightRadius)
                {
                    return true;
                }
            }
            return false;
        }

        public void AddFuel(float amount)
        {
            fuel = Mathf.Clamp(fuel + amount, 0f, maxFuel);
        }

        public string GetInteractionPrompt(GameObject interactor)
        {
            return string.Format("[E] Campfire ({0:0} fuel) - cook", fuel);
        }

        public bool CanInteract(GameObject interactor)
        {
            return true;
        }

        public void Interact(GameObject interactor)
        {
            InventorySystem inventory = interactor != null ? interactor.GetComponent<InventorySystem>() : null;
            if (inventory != null && fuelItem != null && inventory.CountItem(fuelItem) > 0)
            {
                inventory.RemoveItem(fuelItem, 1);
                AddFuel(fuelPerLog);
            }
            if (UIManager.Instance != null)
            {
                UIManager.Instance.OpenCrafting(CraftingStation.Campfire);
            }
        }

        public string CaptureState()
        {
            return fuel.ToString("F2", CultureInfo.InvariantCulture);
        }

        public void ApplyState(string state)
        {
            float parsed;
            if (float.TryParse(state, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed))
            {
                fuel = Mathf.Clamp(parsed, 0f, maxFuel);
            }
        }
    }
}
