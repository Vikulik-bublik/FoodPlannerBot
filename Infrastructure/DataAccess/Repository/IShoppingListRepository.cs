using System.Collections.Generic;
using System.Threading.Tasks;
using FoodPlannerBot.Core.Entities;

namespace FoodPlannerBot.Infrastructure.DataAccess.Repository
{
    public interface IShoppingListRepository
    {
        Task<List<ShoppingListItem>> GetUserShoppingList(long userId);
        Task<bool> AddToShoppingList(ShoppingListItem item);
        Task<bool> RemoveFromShoppingList(int itemId);
        Task<bool> TogglePurchasedStatus(int itemId, long userId);
        Task<bool> ClearPurchasedItems(long userId);
        Task<bool> AddRecipeIngredients(long userId, int recipeId);
        Task<bool> AddCustomItem(long userId, string ingredientName, string quantity = null);
        Task<List<string>> GetIngredientSuggestions(long userId, string query);
        Task<bool> ClearAllItems(long userId);
    }
}
