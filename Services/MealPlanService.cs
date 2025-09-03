using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FoodPlannerBot.Core.Entities;
using FoodPlannerBot.Infrastructure.DataAccess.Repository;
using Microsoft.Extensions.Logging;

namespace FoodPlannerBot.Services
{
    public class MealPlanService
    {
        private readonly IMealPlanRepository _mealPlanRepository;
        private readonly ILogger<MealPlanService> _logger;

        public MealPlanService(IMealPlanRepository mealPlanRepository, ILogger<MealPlanService> logger)
        {
            _mealPlanRepository = mealPlanRepository;
            _logger = logger;
        }

        public async Task<List<MealPlan>> GetUserMealPlan(long userId, DateOnly date)
        {
            return await _mealPlanRepository.GetUserMealPlan(userId, date);
        }

        public async Task<bool> AddToMealPlan(MealPlan mealPlan)
        {
            _logger.LogInformation("Добавлено в план питания: {MealPlan}", mealPlan);

            return await _mealPlanRepository.AddToMealPlan(mealPlan);
        }
        public async Task<bool> MealPlanExists(long userId, DateOnly date, string mealType)
        {
            return await _mealPlanRepository.MealPlanExists(userId, date, mealType);
        }
        public async Task<bool> RemoveFromMealPlan(int mealPlanId)
        {
            _logger.LogInformation("Удаление записи плана питания с ID: {MealPlanId}", mealPlanId);
            return await _mealPlanRepository.RemoveFromMealPlan(mealPlanId);
        }
    }
}
