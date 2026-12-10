using System;
using System.Collections.Generic;
using System.IO;
using Castaway.Crafting;
using Castaway.Enemies;
using UnityEngine;

namespace Castaway.Raft
{
    [Serializable]
    public class RaftCellSave
    {
        public int x;
        public int z;
        public string structureId;
        public float structureHealth = -1f;
        public string structureState;
    }

    [Serializable]
    public class RaftGridSaveData
    {
        public int version = 1;
        public List<RaftCellSave> cells = new List<RaftCellSave>();
    }

    public class RaftCell
    {
        public Vector2Int Coordinate;
        public GameObject FloorObject;
        public RaftStructure Structure;
        public GameObject StructureObject;
    }

    /// <summary>
    /// 2x2 metre tile grid that owns the raft floors and every placed
    /// structure. Serialises to JSON for save/load.
    /// </summary>
    public class RaftGridSystem : MonoBehaviour
    {
        public const float TileSize = 2f;
        public const int StartingRadius = 1;

        [Serializable]
        public class StartingStructure
        {
            public BuildingData building;
            public Vector2Int cell;
        }

        [Header("Prefabs")]
        [SerializeField] private GameObject floorPrefab;
        [SerializeField] private List<BuildingData> buildingCatalog = new List<BuildingData>();
        [SerializeField] private List<StartingStructure> startingStructures = new List<StartingStructure>();

        [Header("Hierarchy")]
        [SerializeField] private Transform floorsRoot;
        [SerializeField] private Transform structuresRoot;

        private readonly Dictionary<Vector2Int, RaftCell> cells = new Dictionary<Vector2Int, RaftCell>();

        public event Action OnGridChanged;

        public int CellCount
        {
            get { return cells.Count; }
        }

        public IReadOnlyList<BuildingData> BuildingCatalog
        {
            get { return buildingCatalog; }
        }

        private void Awake()
        {
            if (floorsRoot == null)
            {
                floorsRoot = transform;
            }
            if (structuresRoot == null)
            {
                structuresRoot = transform;
            }
            BuildStartingGrid();
        }

        private void Start()
        {
            for (int i = 0; i < startingStructures.Count; i++)
            {
                StartingStructure starting = startingStructures[i];
                if (starting != null && starting.building != null)
                {
                    PlaceStructure(starting.cell, starting.building);
                }
            }
        }

        private void BuildStartingGrid()
        {
            if (cells.Count > 0)
            {
                return;
            }
            for (int x = -StartingRadius; x <= StartingRadius; x++)
            {
                for (int z = -StartingRadius; z <= StartingRadius; z++)
                {
                    AddFloor(new Vector2Int(x, z), true, false);
                }
            }
            OnGridChanged?.Invoke();
        }

        public Vector2Int WorldToCell(Vector3 world)
        {
            Vector3 local = transform.InverseTransformPoint(world);
            return new Vector2Int(
                Mathf.RoundToInt(local.x / TileSize),
                Mathf.RoundToInt(local.z / TileSize));
        }

        public Vector3 CellToWorld(Vector2Int cell)
        {
            return transform.TransformPoint(new Vector3(cell.x * TileSize, 0f, cell.y * TileSize));
        }

        public bool HasFloor(Vector2Int cell)
        {
            RaftCell data;
            return cells.TryGetValue(cell, out data);
        }

        public bool HasStructure(Vector2Int cell)
        {
            RaftCell data;
            return cells.TryGetValue(cell, out data) && data.Structure != null;
        }

        public RaftStructure GetStructure(Vector2Int cell)
        {
            RaftCell data;
            if (cells.TryGetValue(cell, out data))
            {
                return data.Structure;
            }
            return null;
        }

        public bool CanPlaceFloor(Vector2Int cell)
        {
            if (HasFloor(cell))
            {
                return false;
            }
            return HasFloor(cell + Vector2Int.left)
                || HasFloor(cell + Vector2Int.right)
                || HasFloor(cell + Vector2Int.up)
                || HasFloor(cell + Vector2Int.down);
        }

        public bool CanPlaceStructure(Vector2Int cell)
        {
            return HasFloor(cell) && !HasStructure(cell);
        }

        public bool AddFloor(Vector2Int cell, bool spawnVisual = true, bool notify = true)
        {
            if (HasFloor(cell))
            {
                return false;
            }

            RaftCell data = new RaftCell { Coordinate = cell };
            cells.Add(cell, data);

            if (spawnVisual && floorPrefab != null)
            {
                GameObject floor = Instantiate(floorPrefab, CellToWorld(cell), transform.rotation, floorsRoot);
                floor.name = string.Format("Raft Floor [{0},{1}]", cell.x, cell.y);
                data.FloorObject = floor;
            }

            if (notify)
            {
                OnGridChanged?.Invoke();
            }
            return true;
        }

        public RaftStructure PlaceStructure(Vector2Int cell, BuildingData building, float health = -1f, string state = null)
        {
            if (building == null || !CanPlaceStructure(cell))
            {
                return null;
            }

            RaftCell data = cells[cell];
            Vector3 position = CellToWorld(cell) + building.localOffset;
            GameObject instance = Instantiate(building.prefab, position, transform.rotation, structuresRoot);
            instance.name = building.displayName + string.Format(" [{0},{1}]", cell.x, cell.y);

            RaftStructure structure = instance.GetComponent<RaftStructure>();
            if (structure == null)
            {
                structure = instance.AddComponent<RaftStructure>();
            }
            HealthComponent healthComponent = instance.GetComponent<HealthComponent>();
            if (healthComponent == null)
            {
                healthComponent = instance.AddComponent<HealthComponent>();
            }
            healthComponent.Initialize(health > 0f ? health : building.maxHealth);
            structure.Initialize(building, this, cell);
            if (!string.IsNullOrEmpty(state))
            {
                structure.ApplyState(state);
            }

            data.Structure = structure;
            data.StructureObject = instance;
            OnGridChanged?.Invoke();
            return structure;
        }

        public void RemoveStructure(Vector2Int cell)
        {
            RaftCell data;
            if (!cells.TryGetValue(cell, out data))
            {
                return;
            }
            if (data.StructureObject != null)
            {
                Destroy(data.StructureObject);
            }
            data.Structure = null;
            data.StructureObject = null;
            OnGridChanged?.Invoke();
        }

        public List<RaftStructure> GetAllStructures()
        {
            List<RaftStructure> result = new List<RaftStructure>();
            foreach (KeyValuePair<Vector2Int, RaftCell> pair in cells)
            {
                if (pair.Value.Structure != null)
                {
                    result.Add(pair.Value.Structure);
                }
            }
            return result;
        }

        public bool IsWorldPositionOnRaft(Vector3 world)
        {
            if (world.y < -0.5f || world.y > 4f)
            {
                return false;
            }
            return HasFloor(WorldToCell(world));
        }

        public Vector3 GetClosestRaftPoint(Vector3 world)
        {
            Vector3 best = transform.position + Vector3.up * 1.2f;
            float bestDistance = float.MaxValue;
            foreach (KeyValuePair<Vector2Int, RaftCell> pair in cells)
            {
                Vector3 point = CellToWorld(pair.Key) + Vector3.up * 0.2f;
                float distance = (point - world).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = point;
                }
            }
            return best + Vector3.up;
        }

        public RaftGridSaveData CaptureSave()
        {
            RaftGridSaveData save = new RaftGridSaveData();
            foreach (KeyValuePair<Vector2Int, RaftCell> pair in cells)
            {
                RaftCell cell = pair.Value;
                RaftCellSave cellSave = new RaftCellSave
                {
                    x = pair.Key.x,
                    z = pair.Key.y
                };
                if (cell.Structure != null && cell.Structure.Data != null)
                {
                    cellSave.structureId = cell.Structure.Data.buildingId;
                    HealthComponent health = cell.Structure.GetComponent<HealthComponent>();
                    cellSave.structureHealth = health != null ? health.CurrentHealth : -1f;
                    cellSave.structureState = cell.Structure.CaptureState();
                }
                save.cells.Add(cellSave);
            }
            return save;
        }

        public void ApplySave(RaftGridSaveData save)
        {
            if (save == null)
            {
                return;
            }
            ClearGrid();
            for (int i = 0; i < save.cells.Count; i++)
            {
                RaftCellSave cell = save.cells[i];
                AddFloor(new Vector2Int(cell.x, cell.z), true, false);
            }
            for (int i = 0; i < save.cells.Count; i++)
            {
                RaftCellSave cell = save.cells[i];
                if (string.IsNullOrEmpty(cell.structureId))
                {
                    continue;
                }
                BuildingData building = FindBuilding(cell.structureId);
                if (building != null)
                {
                    PlaceStructure(new Vector2Int(cell.x, cell.z), building, cell.structureHealth, cell.structureState);
                }
            }
            OnGridChanged?.Invoke();
        }

        public BuildingData FindBuilding(string buildingId)
        {
            for (int i = 0; i < buildingCatalog.Count; i++)
            {
                BuildingData building = buildingCatalog[i];
                if (building != null && building.buildingId == buildingId)
                {
                    return building;
                }
            }
            return null;
        }

        public void ClearGrid()
        {
            foreach (KeyValuePair<Vector2Int, RaftCell> pair in cells)
            {
                if (pair.Value.FloorObject != null)
                {
                    Destroy(pair.Value.FloorObject);
                }
                if (pair.Value.StructureObject != null)
                {
                    Destroy(pair.Value.StructureObject);
                }
            }
            cells.Clear();
        }

        public string SaveToJson()
        {
            return JsonUtility.ToJson(CaptureSave(), true);
        }

        public void LoadFromJson(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                return;
            }
            RaftGridSaveData data = JsonUtility.FromJson<RaftGridSaveData>(json);
            ApplySave(data);
        }

        public void SaveToDisk()
        {
            string path = Path.Combine(Application.persistentDataPath, "castaway_raft.json");
            File.WriteAllText(path, SaveToJson());
        }

        public void LoadFromDisk()
        {
            string path = Path.Combine(Application.persistentDataPath, "castaway_raft.json");
            if (File.Exists(path))
            {
                LoadFromJson(File.ReadAllText(path));
            }
        }
    }
}
