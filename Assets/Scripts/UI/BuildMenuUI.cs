using Castaway.Raft;
using UnityEngine;
using UnityEngine.UI;

namespace Castaway.UI
{
    /// <summary>
    /// Build palette shown while build mode is active.
    /// </summary>
    public class BuildMenuUI : MonoBehaviour
    {
        [SerializeField] private BuildingSystem buildingSystem;
        [SerializeField] private Transform contentRoot;
        [SerializeField] private GameObject entryPrefab;
        [SerializeField] private Text detailsText;
        [SerializeField] private GameObject panel;
        [SerializeField] private Button closeButton;

        private void Awake()
        {
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(HandleClose);
            }
        }

        private void Start()
        {
            if (buildingSystem == null)
            {
                buildingSystem = Object.FindFirstObjectByType<BuildingSystem>();
            }
        }

        private void HandleClose()
        {
            if (buildingSystem != null && buildingSystem.IsBuildMode)
            {
                buildingSystem.ToggleBuildMode();
            }
        }

        public void Refresh()
        {
            if (panel != null)
            {
                panel.SetActive(buildingSystem != null && buildingSystem.IsBuildMode);
            }
            if (buildingSystem == null || contentRoot == null || entryPrefab == null)
            {
                return;
            }

            for (int i = contentRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(contentRoot.GetChild(i).gameObject);
            }

            for (int i = 0; i < buildingSystem.AvailableBuildings.Count; i++)
            {
                BuildingData building = buildingSystem.AvailableBuildings[i];
                if (building == null)
                {
                    continue;
                }
                GameObject instance = Instantiate(entryPrefab, contentRoot);
                BuildEntryUI entry = instance.GetComponent<BuildEntryUI>();
                if (entry != null)
                {
                    entry.Bind(building, i, buildingSystem, i == buildingSystem.SelectedIndex);
                }
            }

            BuildingData selected = buildingSystem.SelectedBuilding;
            if (detailsText != null)
            {
                detailsText.text = selected != null ? selected.displayName + "\n" + selected.description : string.Empty;
            }
        }
    }
}
