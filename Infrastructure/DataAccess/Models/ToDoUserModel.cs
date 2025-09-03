using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using LinqToDB.Mapping;

namespace FoodPlannerBot.Infrastructure.DataAccess.Models
{
    [Table("users")]
    public class ToDoUserModel
    {
        [PrimaryKey, Identity]
        [Column("id")]
        public long Id { get; set; }

        [Column("chat_id")]
        public long ChatId { get; set; }

        [Column("first_name")]
        public string FirstName { get; set; }

        [Column("last_name")]
        public string LastName { get; set; }

        [Column("username")]
        public string Username { get; set; }

        [Column("registration_date")]
        public DateTime RegistrationDate { get; set; }

        [Column("state")]
        public string State { get; set; } = "main";
    }
}
