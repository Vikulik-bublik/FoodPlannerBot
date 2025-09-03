using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FoodPlannerBot.Core.Entities;
using FoodPlannerBot.Core.Entities.FoodPlannerBot.Core.Entities;
using FoodPlannerBot.Infrastructure.DataAccess;
using FoodPlannerBot.Infrastructure.DataAccess.Models;
using LinqToDB;

namespace FoodPlannerBot.Infrastructure.DataAccess.Repository
{
    public class SqlRecipeRepository : IRecipeRepository
    {
        private readonly IDataContextFactory<ToDoDataContext> _factory;

        public SqlRecipeRepository(IDataContextFactory<ToDoDataContext> factory)
        {
            _factory = factory;
        }

        public async Task<Recipe> GetRecipeById(int id)
        {
            using var dbContext = _factory.CreateDataContext();
            var recipeModel = await dbContext.Recipes.FirstOrDefaultAsync(r => r.Id == id);
            return recipeModel != null ? MapFromModel(recipeModel) : null;
        }

        public async Task<List<Recipe>> SearchRecipes(string query, string category = null)
        {
            try
            {
                using var dbContext = _factory.CreateDataContext();

                Console.WriteLine($"Searching recipes with query: '{query}', category: '{category}'");
                var recipesQuery = dbContext.Recipes.AsQueryable();
                if (!string.IsNullOrEmpty(query))
                {
                    var lowerQuery = query.ToLower();
                    var searchTerms = lowerQuery.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

                    recipesQuery = recipesQuery.Where(r =>
                        searchTerms.Any(term =>
                            r.Title.ToLower().Contains(term) ||
                            r.Description.ToLower().Contains(term)
                        )
                    );
                }
                if (!string.IsNullOrEmpty(category))
                {
                    recipesQuery = recipesQuery.Where(r => r.Category.ToLower() == category.ToLower());
                }
                var recipeModels = await recipesQuery.ToListAsync();
                Console.WriteLine($"Found {recipeModels.Count} recipes");

                return recipeModels.Select(MapFromModel).ToList();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error searching recipes: {ex.Message}");
                Console.WriteLine($"StackTrace: {ex.StackTrace}");
                return new List<Recipe>();
            }
        }

        public async Task<List<Recipe>> GetRecipesByCategory(string category)
        {
            using var dbContext = _factory.CreateDataContext();
            var recipeModels = await dbContext.Recipes
                .Where(r => r.Category == category)
                .ToListAsync();

            return recipeModels.Select(MapFromModel).ToList();
        }

        public async Task<int> AddRecipe(Recipe recipe)
        {
            using var dbContext = _factory.CreateDataContext();
            var model = MapToModel(recipe);
            return await dbContext.InsertWithInt32IdentityAsync(model);
        }

        public async Task<bool> UpdateRecipe(Recipe recipe)
        {
            using var dbContext = _factory.CreateDataContext();
            var affectedRows = await dbContext.Recipes
                .Where(r => r.Id == recipe.Id)
                .UpdateAsync(r => new RecipeModel
                {
                    Title = recipe.Title,
                    Description = recipe.Description,
                    Ingredients = recipe.Ingredients,
                    Instructions = recipe.Instructions,
                    Category = recipe.Category,
                    PreparationTime = recipe.PreparationTime,
                    UserId = recipe.UserId,
                    IsPublic = recipe.IsPublic,
                    CreatedDate = recipe.CreatedDate
                });

            return affectedRows > 0;
        }

        public async Task<bool> DeleteRecipe(int id)
        {
            using var dbContext = _factory.CreateDataContext();
            var affectedRows = await dbContext.Recipes
                .Where(r => r.Id == id)
                .DeleteAsync();

            return affectedRows > 0;
        }

        private Recipe MapFromModel(RecipeModel model)
        {
            return new Recipe
            {
                Id = model.Id,
                Title = model.Title,
                Description = model.Description,
                Ingredients = model.Ingredients,
                Instructions = model.Instructions,
                Category = model.Category,
                PreparationTime = model.PreparationTime,
                UserId = model.UserId,
                IsPublic = model.IsPublic,
                CreatedDate = model.CreatedDate
            };
        }

        private RecipeModel MapToModel(Recipe entity)
        {
            return new RecipeModel
            {
                Id = entity.Id,
                Title = entity.Title,
                Description = entity.Description,
                Ingredients = entity.Ingredients,
                Instructions = entity.Instructions,
                Category = entity.Category,
                PreparationTime = entity.PreparationTime,
                UserId = entity.UserId,
                IsPublic = entity.IsPublic,
                CreatedDate = entity.CreatedDate
            };
        }
    }
}
