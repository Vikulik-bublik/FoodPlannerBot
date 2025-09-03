using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using LinqToDB;
using FoodPlannerBot.Infrastructure.DataAccess;
using FoodPlannerBot.Core.Entities;
using FoodPlannerBot.Infrastructure.DataAccess.Models;

namespace FoodPlannerBot.Infrastructure.DataAccess.Repository
{
    public class SqlUserRepository : IUserRepository
    {
        private readonly IDataContextFactory<ToDoDataContext> _factory;

        public SqlUserRepository(IDataContextFactory<ToDoDataContext> factory)
        {
            _factory = factory;
        }

        public async Task<User> GetOrCreateUser(long telegramChatId, string firstName, string lastName = null, string username = null)
        {
            using var dbContext = _factory.CreateDataContext();

            var existingUser = await dbContext.Users
                .FirstOrDefaultAsync(u => u.ChatId == telegramChatId);

            if (existingUser != null)
            {
                return ModelMapper.MapFromModel(existingUser);
            }

            var newUser = new ToDoUserModel
            {
                ChatId = telegramChatId,
                FirstName = firstName,
                LastName = lastName,
                Username = username,
                RegistrationDate = DateTime.UtcNow,
                State = "main"
            };

            newUser.Id = await dbContext.InsertWithInt64IdentityAsync(newUser);

            return ModelMapper.MapFromModel(newUser);
        }

        public async Task<User> GetUserByChatId(long telegramChatId)
        {
            using var dbContext = _factory.CreateDataContext();

            var userModel = await dbContext.Users
                .FirstOrDefaultAsync(u => u.ChatId == telegramChatId);

            return userModel != null ? ModelMapper.MapFromModel(userModel) : null;
        }
        public async Task<User> GetUserById(long userId)
        {
            using var dbContext = _factory.CreateDataContext();

            var userModel = await dbContext.Users
                .FirstOrDefaultAsync(u => u.Id == userId);

            return userModel != null ? ModelMapper.MapFromModel(userModel) : null;
        }

        public async Task<bool> UpdateUserState(long userId, string state)
        {
            using var dbContext = _factory.CreateDataContext();

            var affectedRows = await dbContext.Users
                .Where(u => u.Id == userId)
                .UpdateAsync(u => new ToDoUserModel
                {
                    State = state
                });

            return affectedRows > 0;
        }

        public async Task<List<User>> GetAllUsers()
        {
            using var dbContext = _factory.CreateDataContext();
            var userModels = await dbContext.Users.ToListAsync();
            return userModels.Select(ModelMapper.MapFromModel).ToList();
        }
    }
}
