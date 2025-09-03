using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FoodPlannerBot.Core.Entities;
using FoodPlannerBot.Infrastructure.DataAccess.Models;

namespace FoodPlannerBot.Infrastructure.DataAccess
{
    internal static class ModelMapper
    {
        public static User MapFromModel(ToDoUserModel model)
        {
            return new User
            {
                Id = model.Id,
                TelegramChatId = model.ChatId,
                FirstName = model.FirstName,
                LastName = model.LastName,
                Username = model.Username,
                RegistrationDate = model.RegistrationDate,
                State = model.State
            };
        }
        // В настоящее время не используется, задел на будущее
        public static ToDoUserModel MapToModel(User entity)
        {
            return new ToDoUserModel
            {
                Id = entity.Id,
                ChatId = entity.TelegramChatId,
                FirstName = entity.FirstName,
                LastName = entity.LastName,
                Username = entity.Username,
                RegistrationDate = entity.RegistrationDate,
                State = entity.State
            };
        }

        public static MealTime MapFromModel(MealTimeModel model)
        {
            return new MealTime
            {
                Id = model.Id,
                UserId = model.UserId,
                Name = model.Name,
                Time = model.Time,
                IsActive = model.IsActive,
                ReminderMinutes = model.ReminderMinutes,
                RemindAtTime = model.RemindAtTime
            };
        }

        public static MealTimeModel MapToModel(MealTime entity)
        {
            return new MealTimeModel
            {
                Id = entity.Id,
                UserId = entity.UserId,
                Name = entity.Name,
                Time = entity.Time,
                IsActive = entity.IsActive,
                ReminderMinutes = entity.ReminderMinutes,
                RemindAtTime = entity.RemindAtTime
            };
        }
    }
}
