using Castaway.Raft;
using UnityEngine;
using UnityEngine.UI;

namespace Castaway.UI
{
    /// <summary>
    /// One building row in the build menu.
    /// </summary>
    public class BuildEntryUI : MonoBehaviour
    {
        [SerializeField] private Text nameText;
        [SerializeField] private Text costText;
        [SerializeField] private Button button;
        [SerializeField] private Image highlight;

        private BuildingData data;
        private BuildingSystem buildingSystem;
        private int index;

        public void Bind(BuildingData building, int buildIndex, BuildingSystem system, bool selected)
        {
            data = building;
            index = buildIndex;
            buildingSystem = system;

            if (nameText != null)
            {
                nameText.text = data.displayName;
            }
            if (costText != null)
            {
                costText.text = data.costItem != null
                    ? data.costItem.displayName + " x" + data.costAmount
                    : "Free";
            }
            if (highlight != null)
            {
                highlight.enabled = selected;
            }
            if (button != null)
            {
                button.onClick.RemoveListener(HandleClick);
                button.onClick.AddListener(HandleClick);
            }
        }

        private void HandleClick()
        {
            if (buildingSystem != null)
            {
                buildingSystem.SelectBuilding(index);
            }
        }
    }
}
