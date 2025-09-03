using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using LinqToDB.Mapping;

namespace FoodPlannerBot.Infrastructure.DataAccess.Models
{
    [Table("meal_times")]
    public class MealTimeModel
    {
        [PrimaryKey, Identity]
        [Column("id")]
        public int Id { get; set; }

        [Column("user_id")]
        public long UserId { get; set; }

        [Column("name")]
        public string Name { get; set; }

        [Column("time")]
        public TimeSpan Time { get; set; }

        [Column("is_active")]
        public bool IsActive { get; set; } = true;

        [Column("reminder_minutes")]
        public int ReminderMinutes { get; set; } = 15;

        [Column("remind_at_time")]
        public bool RemindAtTime { get; set; } = true;
    }
}
