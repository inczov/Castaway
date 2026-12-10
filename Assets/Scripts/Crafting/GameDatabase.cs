using System.Collections.Generic;
using UnityEngine;

namespace Castaway.Crafting
{
    /// <summary>
    /// Central registry for items and recipes. Saves reference item ids, so the
    /// database is the single place where ids are resolved back to assets.
    /// </summary>
    [CreateAssetMenu(fileName = "GameDatabase", menuName = "Castaway/Game Database")]
    public class GameDatabase : ScriptableObject
    {
        public List<ItemData> items = new List<ItemData>();
        public List<RecipeData> recipes = new List<RecipeData>();

        public ItemData FindItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                return null;
            }
            for (int i = 0; i < items.Count; i++)
            {
                ItemData item = items[i];
                if (item != null && item.itemId == itemId)
                {
                    return item;
                }
            }
            return null;
        }

        public RecipeData FindRecipe(string recipeId)
        {
            if (string.IsNullOrEmpty(recipeId))
            {
                return null;
            }
            for (int i = 0; i < recipes.Count; i++)
            {
                RecipeData recipe = recipes[i];
                if (recipe != null && recipe.recipeId == recipeId)
                {
                    return recipe;
                }
            }
            return null;
        }
    }
}
