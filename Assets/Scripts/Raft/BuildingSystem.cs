using System.Collections.Generic;
using Castaway.Core;
using Castaway.Crafting;
using Castaway.Player;
using Castaway.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Castaway.Raft
{
    /// <summary>
    /// Build mode (B): grid-snapped ghost preview, green/red validation, and
    /// placement of floors, walls, campfires, workbenches, chests and nets.
    /// </summary>
    public class BuildingSystem : MonoBehaviour
    {
        public static BuildingSystem Instance { get; private set; }

        [Header("References")]
        [SerializeField] private RaftGridSystem raftGrid;
        [SerializeField] private InventorySystem inventory;
        [SerializeField] private IsometricCamera isometricCamera;
        [SerializeField] private List<BuildingData> availableBuildings = new List<BuildingData>();

        [Header("Ghost")]
        [SerializeField] private Material ghostValidMaterial;
        [SerializeField] private Material ghostInvalidMaterial;

        private GameObject ghost;
        private int selectedIndex;
        private Vector2Int currentCell;
        private bool currentValid;
        private bool buildMode;

        public bool IsBuildMode
        {
            get { return buildMode; }
        }

        public int SelectedIndex
        {
            get { return selectedIndex; }
        }

        public BuildingData SelectedBuilding
        {
            get
            {
                if (availableBuildings == null || availableBuildings.Count == 0)
                {
                    return null;
                }
                return availableBuildings[Mathf.Clamp(selectedIndex, 0, availableBuildings.Count - 1)];
            }
        }

        public IReadOnlyList<BuildingData> AvailableBuildings
        {
            get { return availableBuildings; }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (inventory == null)
            {
                inventory = GetComponentInParent<InventorySystem>();
            }
            if (isometricCamera == null)
            {
                isometricCamera = Object.FindFirstObjectByType<IsometricCamera>();
            }
        }

        private void Start()
        {
            if (raftGrid != null && (availableBuildings == null || availableBuildings.Count == 0))
            {
                availableBuildings = new List<BuildingData>();
                for (int i = 0; i < raftGrid.BuildingCatalog.Count; i++)
                {
                    BuildingData building = raftGrid.BuildingCatalog[i];
                    if (building != null && building.showInBuildMenu)
                    {
                        availableBuildings.Add(building);
                    }
                }
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.B))
            {
                ToggleBuildMode();
            }

            if (!buildMode || Time.timeScale <= 0f)
            {
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
            {
                ToggleBuildMode();
                return;
            }

            for (int i = 0; i < availableBuildings.Count && i < 9; i++)
            {
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i)))
                {
                    SelectBuilding(i);
                }
            }

            UpdateGhost();

            if (Input.GetMouseButtonDown(0) && !IsPointerOverUi())
            {
                TryPlace();
            }
        }

        public void ToggleBuildMode()
        {
            buildMode = !buildMode;
            if (buildMode)
            {
                CreateGhost();
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.SetBuildMenu(true);
                }
            }
            else
            {
                DestroyGhost();
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.SetBuildMenu(false);
                }
            }
            if (UIManager.Instance != null && UIManager.Instance.BuildMenu != null)
            {
                UIManager.Instance.BuildMenu.Refresh();
            }
        }

        public void SelectBuilding(int index)
        {
            if (availableBuildings == null || availableBuildings.Count == 0)
            {
                return;
            }
            selectedIndex = Mathf.Clamp(index, 0, availableBuildings.Count - 1);
            CreateGhost();
            if (UIManager.Instance != null && UIManager.Instance.BuildMenu != null)
            {
                UIManager.Instance.BuildMenu.Refresh();
            }
        }

        private void CreateGhost()
        {
            DestroyGhost();
            BuildingData building = SelectedBuilding;
            if (building == null || building.prefab == null)
            {
                return;
            }

            ghost = Instantiate(building.prefab);
            ghost.name = "Build Ghost";
            ghost.SetActive(false);
            SetLayerRecursively(ghost, 2);

            Collider[] colliders = ghost.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                colliders[i].enabled = false;
            }
            MonoBehaviour[] behaviours = ghost.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < behaviours.Length; i++)
            {
                behaviours[i].enabled = false;
            }
            Light[] lights = ghost.GetComponentsInChildren<Light>(true);
            for (int i = 0; i < lights.Length; i++)
            {
                lights[i].enabled = false;
            }
            ParticleSystem[] particles = ghost.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < particles.Length; i++)
            {
                particles[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void DestroyGhost()
        {
            if (ghost != null)
            {
                Destroy(ghost);
                ghost = null;
            }
        }

        private void UpdateGhost()
        {
            if (ghost == null)
            {
                CreateGhost();
                if (ghost == null)
                {
                    return;
                }
            }

            Vector3 point;
            if (isometricCamera == null || !isometricCamera.TryGetGroundPoint(Input.mousePosition, 0f, out point))
            {
                ghost.SetActive(false);
                return;
            }

            currentCell = raftGrid.WorldToCell(point);
            BuildingData building = SelectedBuilding;
            bool canAfford = CanAfford(building);
            if (building.isFloorExtension)
            {
                currentValid = raftGrid.CanPlaceFloor(currentCell) && canAfford;
            }
            else
            {
                currentValid = raftGrid.CanPlaceStructure(currentCell) && canAfford;
            }

            ghost.SetActive(true);
            ghost.transform.position = raftGrid.CellToWorld(currentCell) + building.localOffset;
            ghost.transform.rotation = raftGrid.transform.rotation;

            Material material = currentValid ? ghostValidMaterial : ghostInvalidMaterial;
            if (material != null)
            {
                MeshRenderer[] renderers = ghost.GetComponentsInChildren<MeshRenderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    Material[] materials = renderers[i].sharedMaterials;
                    for (int m = 0; m < materials.Length; m++)
                    {
                        materials[m] = material;
                    }
                    renderers[i].sharedMaterials = materials;
                }
            }
        }

        private bool CanAfford(BuildingData building)
        {
            if (building == null || building.costItem == null || building.costAmount <= 0)
            {
                return true;
            }
            return inventory != null && inventory.CountItem(building.costItem) >= building.costAmount;
        }

        private void TryPlace()
        {
            BuildingData building = SelectedBuilding;
            if (building == null || !currentValid)
            {
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowNotification(CanAfford(building) ? "Cannot build here." : "Missing materials.");
                }
                return;
            }

            bool placed;
            if (building.isFloorExtension)
            {
                placed = raftGrid.AddFloor(currentCell);
            }
            else
            {
                placed = raftGrid.PlaceStructure(currentCell, building) != null;
            }

            if (!placed)
            {
                return;
            }

            if (building.costItem != null && building.costAmount > 0 && inventory != null)
            {
                inventory.RemoveItem(building.costItem, building.costAmount);
            }
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowNotification(building.displayName + " built.");
            }
            UpdateGhost();
        }

        private bool IsPointerOverUi()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        private void SetLayerRecursively(GameObject target, int layer)
        {
            target.layer = layer;
            for (int i = 0; i < target.transform.childCount; i++)
            {
                SetLayerRecursively(target.transform.GetChild(i).gameObject, layer);
            }
        }

        private void OnDestroy()
        {
            DestroyGhost();
        }
    }
}
