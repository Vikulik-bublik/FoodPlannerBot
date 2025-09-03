using System.Collections.Generic;
using System.Threading.Tasks;
using FoodPlannerBot.Core.Entities;
using FoodPlannerBot.Helpers;
using FoodPlannerBot.Infrastructure.DataAccess.Repository;

namespace FoodPlannerBot.Services
{
    public class ShoppingListService
    {
        private readonly IShoppingListRepository _shoppingListRepository;

        public ShoppingListService(IShoppingListRepository shoppingListRepository)
        {
            _shoppingListRepository = shoppingListRepository;
        }

        public async Task<List<ShoppingListItem>> GetUserShoppingList(long userId)
        {
            return await _shoppingListRepository.GetUserShoppingList(userId);
        }

        public async Task<bool> AddRecipeIngredients(long userId, int recipeId)
        {
            return await _shoppingListRepository.AddRecipeIngredients(userId, recipeId);
        }
        public async Task<bool> AddCustomItem(long userId, string ingredientName, string quantity = null)
        {
            return await _shoppingListRepository.AddCustomItem(userId, ingredientName, quantity);
        }

        public async Task<bool> TogglePurchasedStatus(int itemId, long userId)
        {
            return await _shoppingListRepository.TogglePurchasedStatus(itemId, userId);
        }

        public async Task<bool> ClearPurchasedItems(long userId)
        {
            return await _shoppingListRepository.ClearPurchasedItems(userId);
        }
        public async Task<bool> ClearAllItems(long userId)
        {
            return await _shoppingListRepository.ClearAllItems(userId);
        }

        public async Task<string> FormatShoppingList(List<ShoppingListItem> items)
        {
            if (items == null || items.Count == 0)
                return "🛒 *Ваш список покупок пуст!*\n\nДобавьте ингредиенты из рецептов или вручную.";

            var message = "🛒 *Ваш список покупок:*\n\n";
            var groupedItems = items.GroupBy(i => i.Category);

            foreach (var group in groupedItems.OrderBy(g => g.Key))
            {
                message += $"📦 *{group.Key}*:\n";
                foreach (var item in group.OrderBy(i => i.IngredientName))
                {
                    var status = item.IsPurchased ? "✅" : "⬜";
                    var quantity = string.IsNullOrEmpty(item.Quantity) ? "" : $" - {MessageHelper.EscapeHtml(item.Quantity)}";
                    message += $"{status} {MessageHelper.EscapeHtml(item.IngredientName)}{quantity}\n";
                }
                message += "\n";
            }

            var purchased = items.Count(i => i.IsPurchased);
            var total = items.Count;
            message += $"📊 *Прогресс:* {purchased}/{total} ({purchased * 100 / total}%)\n\n";
            message += "💡 Используйте кнопки ниже для управления";

            return message;
        }
    }
}
