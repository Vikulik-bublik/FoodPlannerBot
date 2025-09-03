using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FoodPlannerBot.Core.Entities;
using FoodPlannerBot.Infrastructure.DataAccess;
using FoodPlannerBot.Infrastructure.DataAccess.Models;
using LinqToDB;

namespace FoodPlannerBot.Infrastructure.DataAccess.Repository
{
    public class SqlMealTimeRepository : IMealTimeRepository
    {
        private readonly IDataContextFactory<ToDoDataContext> _factory;

        public SqlMealTimeRepository(IDataContextFactory<ToDoDataContext> factory)
        {
            _factory = factory;
        }

        public async Task<List<MealTime>> GetUserMealTimes(long userId)
        {
            using var dbContext = _factory.CreateDataContext();

            var mealTimeModels = await dbContext.MealTimes
                .Where(m => m.UserId == userId)
                .OrderBy(m => m.Time)
                .ToListAsync();

            return mealTimeModels.Select(ModelMapper.MapFromModel).ToList();
        }

        public async Task<bool> AddMealTime(MealTime mealTime)
        {
            using var dbContext = _factory.CreateDataContext();

            var model = ModelMapper.MapToModel(mealTime);
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model);
            mealTime.Id = model.Id;

            return true;
        }

        public async Task<bool> RemoveMealTime(int mealTimeId)
        {
            using var dbContext = _factory.CreateDataContext();

            var affectedRows = await dbContext.MealTimes
                .Where(m => m.Id == mealTimeId)
                .DeleteAsync();

            return affectedRows > 0;
        }

        public async Task<bool> UpdateMealTimeFields(int mealTimeId, string name, TimeSpan time, bool isActive)
        {
            using var dbContext = _factory.CreateDataContext();

            var affectedRows = await dbContext.MealTimes
                .Where(m => m.Id == mealTimeId)
                .UpdateAsync(m => new MealTimeModel
                {
                    Name = name,
                    Time = time,
                    IsActive = isActive
                });

            return affectedRows > 0;
        }
        public async Task<bool> DeleteAllUserMealTimes(long userId)
        {
            using var dbContext = _factory.CreateDataContext();

            var affectedRows = await dbContext.MealTimes
                .Where(m => m.UserId == userId)
                .DeleteAsync();

            return affectedRows >= 0;
        }
        public async Task<bool> UpdateMealTimeReminderSettings(int mealTimeId, int reminderMinutes, bool remindAtTime, bool isActive)
        {
            using var dbContext = _factory.CreateDataContext();

            var affectedRows = await dbContext.MealTimes
                .Where(m => m.Id == mealTimeId)
                .UpdateAsync(m => new MealTimeModel
                {
                    ReminderMinutes = reminderMinutes,
                    RemindAtTime = remindAtTime,
                    IsActive = isActive
                });

            return affectedRows > 0;
        }
    }
}
