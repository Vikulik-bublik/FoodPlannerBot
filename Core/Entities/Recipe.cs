using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FoodPlannerBot.Core.Entities
{
    namespace FoodPlannerBot.Core.Entities
    {
        // Сущность рецепты
        public class Recipe
        {
            public int Id { get; set; }
            public string Title { get; set; }
            public string Description { get; set; }
            public string Ingredients { get; set; }
            public string Instructions { get; set; }
            public string Category { get; set; }
            public int PreparationTime { get; set; }
            public long? UserId { get; set; }
            public bool IsPublic { get; set; }
            public DateTime CreatedDate { get; set; }
        }
    }
}
