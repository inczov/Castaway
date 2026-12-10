using System;
using System.Collections.Generic;
using UnityEngine;

namespace Castaway.Crafting
{
    /// <summary>
    /// Validates and executes recipes against the player's inventory and the
    /// crafting station the player is currently using.
    /// </summary>
    public class CraftingSystem : MonoBehaviour
    {
        [SerializeField] private InventorySystem inventory;
        [SerializeField] private GameDatabase database;

        public event Action<RecipeData> OnCrafted;

        public InventorySystem Inventory
        {
            get { return inventory; }
        }

        public GameDatabase Database
        {
            get { return database; }
        }

        private void Awake()
        {
            if (inventory == null)
            {
                inventory = GetComponent<InventorySystem>();
            }
        }

        public void SetDatabase(GameDatabase gameDatabase)
        {
            database = gameDatabase;
        }

        public bool StationSatisfies(CraftingStation available, CraftingStation required)
        {
            if (required == CraftingStation.None)
            {
                return true;
            }
            return available == required;
        }

        public bool CanCraft(RecipeData recipe, CraftingStation station)
        {
            if (recipe == null || recipe.output == null || inventory == null)
            {
                return false;
            }
            if (!StationSatisfies(station, recipe.requiredStation))
            {
                return false;
            }
            for (int i = 0; i < recipe.ingredients.Count; i++)
            {
                Ingredient ingredient = recipe.ingredients[i];
                if (ingredient == null || ingredient.item == null)
                {
                    continue;
                }
                if (inventory.CountItem(ingredient.item) < ingredient.amount)
                {
                    return false;
                }
            }
            return true;
        }

        public bool Craft(RecipeData recipe, CraftingStation station)
        {
            if (!CanCraft(recipe, station))
            {
                return false;
            }

            for (int i = 0; i < recipe.ingredients.Count; i++)
            {
                Ingredient ingredient = recipe.ingredients[i];
                if (ingredient == null || ingredient.item == null)
                {
                    continue;
                }
                inventory.RemoveItem(ingredient.item, ingredient.amount);
            }

            bool preferHotbar = recipe.output.category == ItemCategory.Tool
                || recipe.output.category == ItemCategory.Weapon
                || recipe.output.category == ItemCategory.Consumable;
            inventory.AddItem(recipe.output, recipe.outputAmount, preferHotbar);

            OnCrafted?.Invoke(recipe);
            return true;
        }

        public List<RecipeData> GetRecipes(CraftingStation station, bool onlyCraftable)
        {
            List<RecipeData> result = new List<RecipeData>();
            if (database == null)
            {
                return result;
            }
            for (int i = 0; i < database.recipes.Count; i++)
            {
                RecipeData recipe = database.recipes[i];
                if (recipe == null)
                {
                    continue;
                }
                if (!StationSatisfies(station, recipe.requiredStation))
                {
                    continue;
                }
                if (onlyCraftable && !CanCraft(recipe, station))
                {
                    continue;
                }
                result.Add(recipe);
            }
            return result;
        }
    }
}
