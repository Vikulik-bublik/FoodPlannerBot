using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using LinqToDB.Mapping;

namespace FoodPlannerBot.Infrastructure.DataAccess.Models
{
    [Table("shopping_list")]
    public class ShoppingListItemModel
    {
        [PrimaryKey, Identity]
        [Column("id")]
        public int Id { get; set; }

        [Column("user_id")]
        public long UserId { get; set; }

        [Column("ingredient_name")]
        public string IngredientName { get; set; }

        [Column("quantity")]
        public string Quantity { get; set; }

        [Column("category")]
        public string Category { get; set; }

        [Column("is_purchased")]
        public bool IsPurchased { get; set; }

        [Column("created_at")]
        public DateTime CreatedAt { get; set; }

        [Column("recipe_id")]
        public int? RecipeId { get; set; }
    }
}
