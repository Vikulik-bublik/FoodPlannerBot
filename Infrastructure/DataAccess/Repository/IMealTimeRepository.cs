using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using LinqToDB;
using FoodPlannerBot.Infrastructure.DataAccess;
using FoodPlannerBot.Core.Entities;

namespace FoodPlannerBot.Infrastructure.DataAccess.Repository
{
    public interface IMealTimeRepository
    {
        Task<List<MealTime>> GetUserMealTimes(long userId);
        Task<bool> AddMealTime(MealTime mealTime);
        Task<bool> RemoveMealTime(int mealTimeId);
        Task<bool> UpdateMealTimeFields(int mealTimeId, string name, TimeSpan time, bool isActive);
        Task<bool> DeleteAllUserMealTimes(long userId);
        Task<bool> UpdateMealTimeReminderSettings(int mealTimeId, int reminderMinutes, bool remindAtTime, bool isActive);
    }
}
