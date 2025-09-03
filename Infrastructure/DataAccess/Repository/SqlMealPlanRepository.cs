using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using FoodPlannerBot.Core.Entities;
using FoodPlannerBot.Infrastructure.DataAccess;
using FoodPlannerBot.Infrastructure.DataAccess.Models;
using LinqToDB;

namespace FoodPlannerBot.Infrastructure.DataAccess.Repository
{
    public class SqlMealPlanRepository : IMealPlanRepository
    {
        private readonly IDataContextFactory<ToDoDataContext> _factory;

        public SqlMealPlanRepository(IDataContextFactory<ToDoDataContext> factory)
        {
            _factory = factory;
        }

        public async Task<List<MealPlan>> GetUserMealPlan(long userId, DateOnly date)
        {
            using var dbContext = _factory.CreateDataContext();
            var mealPlanModels = await dbContext.MealPlans
                .Where(mp => mp.UserId == userId && mp.Date == date)
                .ToListAsync();

            return mealPlanModels.Select(MapFromModel).ToList();
        }

        public async Task<bool> AddToMealPlan(MealPlan mealPlan)
        {
            using var dbContext = _factory.CreateDataContext();
            var model = MapToModel(mealPlan);
            await dbContext.InsertAsync(model);
            return true;
        }

        public async Task<bool> RemoveFromMealPlan(int mealPlanId)
        {
            using var dbContext = _factory.CreateDataContext();
            var affectedRows = await dbContext.MealPlans
                .Where(mp => mp.Id == mealPlanId)
                .DeleteAsync();

            return affectedRows > 0;
        }

        private MealPlan MapFromModel(MealPlanModel model)
        {
            return new MealPlan
            {
                Id = model.Id,
                UserId = model.UserId,
                Date = model.Date,
                RecipeId = model.RecipeId,
                MealType = model.MealType
            };
        }

        private MealPlanModel MapToModel(MealPlan entity)
        {
            return new MealPlanModel
            {
                Id = entity.Id,
                UserId = entity.UserId,
                Date = entity.Date,
                RecipeId = entity.RecipeId,
                MealType = entity.MealType
            };
        }
        public async Task<bool> MealPlanExists(long userId, DateOnly date, string mealType)
        {
            using var dbContext = _factory.CreateDataContext();
            return await dbContext.MealPlans
                .AnyAsync(mp => mp.UserId == userId &&
                               mp.Date == date &&
                               mp.MealType == mealType);
        }
    }
}
