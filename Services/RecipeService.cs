using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FoodPlannerBot.Core.Entities.FoodPlannerBot.Core.Entities;
using FoodPlannerBot.Infrastructure.DataAccess.Repository;

namespace FoodPlannerBot.Services
{
    public class RecipeService
    {
        private readonly IRecipeRepository _recipeRepository;

        public RecipeService(IRecipeRepository recipeRepository)
        {
            _recipeRepository = recipeRepository;
        }

        public async Task<Recipe> GetRecipeById(int recipeId)
        {
            return await _recipeRepository.GetRecipeById(recipeId);
        }

        public async Task<List<Recipe>> SearchRecipes(string query, string category = null)
        {
            return await _recipeRepository.SearchRecipes(query, category);
        }
    }
}
