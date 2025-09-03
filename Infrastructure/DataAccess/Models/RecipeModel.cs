using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using LinqToDB.Mapping;

namespace FoodPlannerBot.Infrastructure.DataAccess.Models
{
    [Table("recipes")]
    public class RecipeModel
    {
        [PrimaryKey, Identity]
        [Column("id")]
        public int Id { get; set; }

        [Column("title")]
        public string Title { get; set; }

        [Column("description")]
        public string Description { get; set; }

        [Column("ingredients")]
        public string Ingredients { get; set; }

        [Column("instructions")]
        public string Instructions { get; set; }

        [Column("category")]
        public string Category { get; set; }

        [Column("preparation_time")]
        public int PreparationTime { get; set; }

        [Column("user_id")]
        public long? UserId { get; set; }

        [Column("is_public")]
        public bool IsPublic { get; set; }

        [Column("created_date")]
        public DateTime CreatedDate { get; set; }
    }
}
