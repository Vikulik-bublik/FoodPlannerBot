using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FoodPlannerBot.Core.Entities
{
    // Сущность время приема пиищи
    public class MealTime : IComparable<MealTime>
    {
        public int Id { get; set; }
        public long UserId { get; set; }
        public string Name { get; set; }
        public TimeSpan Time { get; set; }
        public bool IsActive { get; set; } = true;
        public int ReminderMinutes { get; set; } = 15; 
        public bool RemindAtTime { get; set; } = true; 
        public MealTime() { }

        public int CompareTo(MealTime other)
        {
            if (other == null) return 1;
            return Time.CompareTo(other.Time);
        }
    }
}
