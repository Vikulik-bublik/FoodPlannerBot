using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FoodPlannerBot.Core.Entities;

namespace FoodPlannerBot.Infrastructure.DataAccess.Repository
{
    public interface IMealPlanRepository
    {
        Task<List<MealPlan>> GetUserMealPlan(long userId, DateOnly date);
        Task<bool> AddToMealPlan(MealPlan mealPlan);
        Task<bool> RemoveFromMealPlan(int mealPlanId);
        Task<bool> MealPlanExists(long userId, DateOnly date, string mealType);
    }
}
