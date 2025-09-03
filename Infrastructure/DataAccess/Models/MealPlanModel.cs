using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using LinqToDB.Mapping;

namespace FoodPlannerBot.Infrastructure.DataAccess.Models
{
    [Table("meal_plans")]
    public class MealPlanModel
    {
        [PrimaryKey, Identity]
        [Column("id")]
        public int Id { get; set; }

        [Column("user_id")]
        public long UserId { get; set; }

        [Column("date")]
        public DateOnly Date { get; set; }

        [Column("recipe_id")]
        public int RecipeId { get; set; }

        [Column("meal_type")]
        public string MealType { get; set; }

        [Column("created_at")]
        public DateTime CreatedAt { get; set; }
    }
}
