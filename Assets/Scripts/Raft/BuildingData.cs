using Castaway.Crafting;
using UnityEngine;

namespace Castaway.Raft
{
    public enum BuildingCategory
    {
        Structure,
        Defense,
        Utility,
        Storage,
        Production
    }

    /// <summary>
    /// ScriptableObject definition for everything placeable on the raft grid.
    /// The auto-builder creates one asset per building prefab.
    /// </summary>
    [CreateAssetMenu(fileName = "Building", menuName = "Castaway/Building")]
    public class BuildingData : ScriptableObject
    {
        [Header("Identity")]
        public string buildingId = "building";
        public string displayName = "Building";
        [TextArea(2, 4)] public string description;
        public Sprite icon;
        public BuildingCategory category = BuildingCategory.Structure;

        [Header("Placement")]
        public GameObject prefab;
        public Vector3 localOffset;
        public bool isFloorExtension;
        public bool requiresFloor = true;
        public bool showInBuildMenu = true;

        [Header("Gameplay")]
        public ItemData costItem;
        public int costAmount = 1;
        public float maxHealth = 100f;
    }
}
