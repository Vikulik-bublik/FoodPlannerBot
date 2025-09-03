using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FoodPlannerBot.Core.Entities
{
    public class ShoppingListItem
    {
        // Сущность корзина покупок
        public int Id { get; set; }
        public long UserId { get; set; }
        public string IngredientName { get; set; }
        public string Quantity { get; set; }
        public string Category { get; set; }
        public bool IsPurchased { get; set; }
        public DateTime CreatedAt { get; set; }
        public int? RecipeId { get; set; }
    }
}
