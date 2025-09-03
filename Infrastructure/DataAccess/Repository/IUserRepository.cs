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
    public interface IUserRepository
    {
        Task<User> GetOrCreateUser(long telegramChatId, string firstName, string lastName = null, string username = null);
        Task<User> GetUserByChatId(long telegramChatId);
        Task<User> GetUserById(long userId);
        Task<bool> UpdateUserState(long userId, string state);
        Task<List<User>> GetAllUsers();
    }
}
