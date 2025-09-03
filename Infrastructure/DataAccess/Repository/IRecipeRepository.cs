using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FoodPlannerBot.Core.Entities.FoodPlannerBot.Core.Entities;

namespace FoodPlannerBot.Infrastructure.DataAccess.Repository
{
    public interface IRecipeRepository
    {
        Task<Recipe> GetRecipeById(int id);
        Task<List<Recipe>> SearchRecipes(string query, string category = null);
        Task<List<Recipe>> GetRecipesByCategory(string category); // Задел на будущее
        Task<int> AddRecipe(Recipe recipe); // Задел на будущее
        Task<bool> UpdateRecipe(Recipe recipe); // Задел на будущее
        Task<bool> DeleteRecipe(int id); // Задел на будущее
    }
}
