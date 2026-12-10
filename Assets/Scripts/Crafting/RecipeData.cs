using System;
using System.Collections.Generic;
using UnityEngine;

namespace Castaway.Crafting
{
    public enum CraftingStation
    {
        None,
        Campfire,
        Workbench
    }

    [Serializable]
    public class Ingredient
    {
        public ItemData item;
        public int amount = 1;
    }

    /// <summary>
    /// ScriptableObject recipe. The auto-builder creates the starter recipes
    /// (stone axe, stone pickaxe, wooden spear, rope, cooked fish).
    /// </summary>
    [CreateAssetMenu(fileName = "Recipe", menuName = "Castaway/Recipe")]
    public class RecipeData : ScriptableObject
    {
        public string recipeId = "recipe";
        public string displayName = "Recipe";
        public ItemData output;
        public int outputAmount = 1;
        public List<Ingredient> ingredients = new List<Ingredient>();
        public CraftingStation requiredStation = CraftingStation.None;

        public bool Matches(ItemData item, int count)
        {
            if (item == null || count <= 0)
            {
                return false;
            }
            for (int i = 0; i < ingredients.Count; i++)
            {
                Ingredient ingredient = ingredients[i];
                if (ingredient.item == item && ingredient.amount <= count)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
