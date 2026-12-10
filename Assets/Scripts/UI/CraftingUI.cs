using System.Collections.Generic;
using Castaway.Crafting;
using UnityEngine;
using UnityEngine.UI;

namespace Castaway.UI
{
    /// <summary>
    /// Crafting window shared by the campfire and the workbench.
    /// </summary>
    public class CraftingUI : MonoBehaviour
    {
        [SerializeField] private CraftingSystem crafting;
        [SerializeField] private Transform contentRoot;
        [SerializeField] private GameObject recipeEntryPrefab;
        [SerializeField] private Text stationText;
        [SerializeField] private GameObject panel;
        [SerializeField] private Button closeButton;

        private CraftingStation currentStation;

        public CraftingStation CurrentStation
        {
            get { return currentStation; }
        }

        private void Awake()
        {
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(Close);
            }
        }

        private void Start()
        {
            if (crafting == null)
            {
                crafting = Object.FindFirstObjectByType<CraftingSystem>();
            }
        }

        public void Open(CraftingStation station)
        {
            currentStation = station;
            if (panel != null)
            {
                panel.SetActive(true);
            }
            if (stationText != null)
            {
                stationText.text = station == CraftingStation.None ? "Crafting" : station + " Crafting";
            }
            Refresh();
        }

        public void Close()
        {
            if (panel != null)
            {
                panel.SetActive(false);
            }
        }

        public void Refresh()
        {
            if (contentRoot == null || recipeEntryPrefab == null || crafting == null)
            {
                return;
            }
            for (int i = contentRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(contentRoot.GetChild(i).gameObject);
            }

            List<RecipeData> recipes = crafting.GetRecipes(currentStation, false);
            for (int i = 0; i < recipes.Count; i++)
            {
                GameObject instance = Instantiate(recipeEntryPrefab, contentRoot);
                RecipeEntryUI entry = instance.GetComponent<RecipeEntryUI>();
                if (entry != null)
                {
                    entry.Bind(recipes[i], crafting, currentStation, Refresh);
                }
            }
        }
    }
}
