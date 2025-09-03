using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FoodPlannerBot.Infrastructure.DataAccess.Models;
using LinqToDB;
using LinqToDB.Data;

namespace FoodPlannerBot.Infrastructure.DataAccess
{
    public class ToDoDataContext : DataConnection
    {
        public ToDoDataContext(string connectionString) : base(ProviderName.PostgreSQL, connectionString) { }

        public ITable<ToDoUserModel> Users => this.GetTable<ToDoUserModel>();
        public ITable<MealTimeModel> MealTimes => this.GetTable<MealTimeModel>();
        public ITable<RecipeModel> Recipes => this.GetTable<RecipeModel>();
        public ITable<MealPlanModel> MealPlans => this.GetTable<MealPlanModel>();
        public ITable<ShoppingListItemModel> ShoppingList => this.GetTable<ShoppingListItemModel>();
    }
}
