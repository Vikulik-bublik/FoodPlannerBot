using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FoodPlannerBot.Core.Entities
{
    public class User
    {
        // Сущность пользователи
        public long Id { get; set; }
        public long TelegramChatId { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Username { get; set; }
        public DateTime RegistrationDate { get; set; }
        public string State { get; set; } = "main";
    }
}
