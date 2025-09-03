using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FoodPlannerBot.Core.Entities.FoodPlannerBot.Core.Entities;

namespace FoodPlannerBot.Core.Entities
{
    // Сущность план питания
    public class MealPlan
    {
        public int Id { get; set; }
        public long UserId { get; set; }
        public DateOnly Date { get; set; }
        public int RecipeId { get; set; }
        public string MealType { get; set; }
        public Recipe Recipe { get; set; }
    }
}
