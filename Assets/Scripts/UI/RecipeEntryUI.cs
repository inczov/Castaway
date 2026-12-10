using System.Collections.Generic;
using System.Text;
using Castaway.Crafting;
using UnityEngine;
using UnityEngine.UI;

namespace Castaway.UI
{
    /// <summary>
    /// One row in the crafting window. Shows the recipe, ingredient list and a
    /// craft button wired to the CraftingSystem.
    /// </summary>
    public class RecipeEntryUI : MonoBehaviour
    {
        [SerializeField] private Text nameText;
        [SerializeField] private Text ingredientsText;
        [SerializeField] private Button craftButton;

        private RecipeData recipe;
        private CraftingSystem crafting;
        private CraftingStation station;
        private System.Action onCrafted;

        public void Bind(RecipeData data, CraftingSystem craftingSystem, CraftingStation currentStation, System.Action refresh)
        {
            recipe = data;
            crafting = craftingSystem;
            station = currentStation;
            onCrafted = refresh;

            if (nameText != null)
            {
                nameText.text = recipe.displayName;
            }
            if (ingredientsText != null)
            {
                ingredientsText.text = BuildIngredients(recipe);
            }
            if (craftButton != null)
            {
                craftButton.interactable = crafting != null && crafting.CanCraft(recipe, station);
                craftButton.onClick.RemoveListener(HandleCraft);
                craftButton.onClick.AddListener(HandleCraft);
            }
        }

        private string BuildIngredients(RecipeData data)
        {
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < data.ingredients.Count; i++)
            {
                Ingredient ingredient = data.ingredients[i];
                if (ingredient == null || ingredient.item == null)
                {
                    continue;
                }
                if (builder.Length > 0)
                {
                    builder.Append(", ");
                }
                builder.Append(ingredient.item.displayName);
                builder.Append(" x");
                builder.Append(ingredient.amount);
            }
            if (data.requiredStation != CraftingStation.None)
            {
                if (builder.Length > 0)
                {
                    builder.Append("  |  ");
                }
                builder.Append(data.requiredStation);
            }
            return builder.ToString();
        }

        private void HandleCraft()
        {
            if (crafting != null && crafting.Craft(recipe, station))
            {
                if (onCrafted != null)
                {
                    onCrafted.Invoke();
                }
            }
        }
    }
}
