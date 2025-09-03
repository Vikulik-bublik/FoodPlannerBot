using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FoodPlannerBot.Core.Entities;
using FoodPlannerBot.Infrastructure.DataAccess;
using FoodPlannerBot.Infrastructure.DataAccess.Models;
using LinqToDB;

namespace FoodPlannerBot.Infrastructure.DataAccess.Repository
{
    public class SqlShoppingListRepository : IShoppingListRepository
    {
        private readonly IDataContextFactory<ToDoDataContext> _factory;

        public SqlShoppingListRepository(IDataContextFactory<ToDoDataContext> factory)
        {
            _factory = factory;
        }

        public async Task<List<ShoppingListItem>> GetUserShoppingList(long userId)
        {
            using var dbContext = _factory.CreateDataContext();
            var items = await dbContext.ShoppingList
                .Where(item => item.UserId == userId)
                .OrderBy(item => item.Category)
                .ThenBy(item => item.IngredientName)
                .ToListAsync();

            return items.Select(MapFromModel).ToList();
        }

        public async Task<bool> AddToShoppingList(ShoppingListItem item)
        {
            using var dbContext = _factory.CreateDataContext();
            var model = MapToModel(item);
            await dbContext.InsertAsync(model);
            return true;
        }

        public async Task<bool> AddRecipeIngredients(long userId, int recipeId)
        {
            try
            {
                using var dbContext = _factory.CreateDataContext();

                var recipe = await dbContext.Recipes.FirstOrDefaultAsync(r => r.Id == recipeId);
                if (recipe == null)
                {
                    Console.WriteLine($"Рецепт с ID {recipeId} не найден");
                    return false;
                }

                Console.WriteLine($"Найден рецепт: {recipe.Title}");

                var ingredients = ParseIngredients(recipe.Ingredients);
                Console.WriteLine($"Извлечено {ingredients.Count} ингредиентов");

                foreach (var ingredient in ingredients)
                {
                    try
                    {
                        var shoppingItem = new ShoppingListItemModel
                        {
                            UserId = userId,
                            IngredientName = ingredient.Key,
                            Quantity = ingredient.Value,
                            Category = GetIngredientCategory(ingredient.Key),
                            RecipeId = recipeId,
                            CreatedAt = DateTime.UtcNow
                        };

                        await dbContext.InsertAsync(shoppingItem);
                        Console.WriteLine($"Добавлен ингредиент: {ingredient.Key}");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Ошибка при добавлении {ingredient.Key}: {ex.Message}");
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Общая ошибка в AddRecipeIngredients: {ex}");
                return false;
            }
        }

        private Dictionary<string, string> ParseIngredients(string ingredientsText)
{
            var result = new Dictionary<string, string>();

            if (string.IsNullOrEmpty(ingredientsText))
            {
                Console.WriteLine("Текст ингредиентов пуст");
                return result;
            }

            var lines = ingredientsText.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            Console.WriteLine($"Найдено {lines.Length} строк ингредиентов");

            foreach (var line in lines)
            {
                try
                {
                    char[] separators = { '-', ':', '—', '–', ',' };
                    var parts = line.Split(separators, 2, StringSplitOptions.RemoveEmptyEntries);

                    if (parts.Length >= 2)
                    {
                        var name = parts[0].Trim();
                        var quantity = parts[1].Trim();

                        if (!string.IsNullOrEmpty(name))
                        {
                            if (result.ContainsKey(name))
                            {
                                result[name] = $"{result[name]}, {quantity}";
                            }
                            else
                            {
                                result[name] = quantity;
                            }
                            Console.WriteLine($"Добавлен: {name} - {quantity}");
                        }
                    }
                    else if (parts.Length == 1)
                    {
                        var name = parts[0].Trim();
                        if (!string.IsNullOrEmpty(name) && !result.ContainsKey(name))
                        {
                            result[name] = string.Empty;
                            Console.WriteLine($"Добавлен (без количества): {name}");
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Ошибка парсинга строки '{line}': {ex.Message}");
                }
            }

            return result;
        }

        private string GetIngredientCategory(string ingredientName)
        {
            if (string.IsNullOrEmpty(ingredientName))
                return "Прочее";
            var lowerName = ingredientName.ToLower();
            var categories = new Dictionary<string, string[]>
            {
                ["Овощи"] = new[] { "помидор", "огурец", "картош", "морков", "лук", "капуст", "перец", "баклажан", "кабачок", "тыква", "редис", "свекла", "салат", "шпинат", "зелень", "редис", "редька", "петрушка", "укроп", "базилик", "щавель", "сельдерей", "брокколи", "цветная капуста", "брюссельская капуста", "артишок", "спаржа", "имбирь", "чеснок", "сельдерей" },
                ["Фрукты"] = new[] { "яблок", "банан", "апельсин", "лимон", "груш", "персик", "абрикос", "слива", "виноград", "киви", "манго", "ананас", "гранат", "дыня", "арбуз", "клубника", "малина", "черника", "голубика", "ежевика", "клюква", "вишня", "черешня", "инжир", "финик", "хурма", "папайя", "нектарин", "личи", "мандарин", "грейпфрут", "помело", "лайм" },
                ["Мясо и птица"] = new[] { "куриц", "индейк", "утк", "гус", "говядин", "свинин", "баран", "телятин", "оленина", "кролик", "фарш", "грудинк", "окорок", "крыль", "ножк", "бедр", "голяшк", "вырезк", "корейк", "ребрышк", "бекон", "ветчин", "колбас", "сосиск", "сардельк", "паштет", "печень", "сердце", "язык" },
                ["Рыба и морепродукты"] = new[] { "рыб", "лосос", "семг", "форель", "тунец", "сельд", "скумбр", "окун", "треск", "пикш", "камбала", "палтус", "дорадо", "сибас", "карп", "щук", "сом", "икра", "креветк", "кальмар", "миди", "осьминог", "устриц", "гребешок", "краб", "омары", "лобстер", "рак" },
                ["Молочные продукты"] = new[] { "молок", "сыр", "творог", "сметан", "йогурт", "кефир", "ряженк", "простокваш", "варенец", "масло сливоч", "сливки", "творожок", "йогурт", "кефир", "ряженка", "сметана", "мацони", "катык", "айран", "тан", "кумыс", "брынза", "сулугуни", "моцарелла", "чеддер", "пармезан", "рикотта", "фета", "творожный сыр", "плавленый сыр", "сливочный сыр", "сгущенка" },
                ["Бакалея"] = new[] { "макарон", "спагетти", "паста", "рис", "гречк", "овес", "пшен", "перлов", "манк", "кускус", "булгур", "киноа", "нут", "фасол", "чечевиц", "горох", "соя", "маш", "мук", "сахар", "соль", "крупа", "хлопь", "отруб", "масло растительн", "масло оливков", "масло подсолнеч", "масло кокосов", "масло льнян", "уксус", "соус", "кетчуп", "майонез", "горчиц", "хрен", "аджик", "томатная паста", "специи", "перец черный", "перец красный", "лавровый лист", "корица", "гвоздика", "имбирь", "куркума", "карри", "паприка", "кориандр", "базилик", "орегано", "розмарин", "тимьян", "мускатный орех", "ваниль", "разрыхлитель", "сода", "дрожжи", "желатин", "агар", "крахмал" },
                ["Хлебобулочные"] = new[] { "хлеб", "булка", "батон", "лаваш", "лепешк", "сухар", "булочк", "пирожок", "печенье", "кекс", "круассан", "блин", "оладь", "вафл", "пряник", "сушк", "багель", "тост", "гренк", "сухарик", "крекер", "галет", "хлебец" },
                ["Напитки"] = new[] { "сок", "вода", "чай", "кофе", "компот", "морс", "лимонад", "газировка", "минералка", "квас", "кисель", "какао", "горячий шоколад", "энергетик", "спортивный напиток", "смузи", "коктейль", "пиво", "вино", "шампанское", "водка", "коньяк", "виски", "ром", "джин", "текила", "вермут", "ликер", "наливка", "сидр", "медовуха" },
                ["Яйца"] = new[] { "яйц", "яичн" },
                ["Орехи и сухофрукты"] = new[] { "орех", "миндаль", "грецкий", "арахис", "фисташк", "кешью", "фундук", "кедровый", "бразильский", "пекан", "макадамия", "кешью", "кедровый орех", "изюм", "кураг", "чернослив", "финик", "инжир", "урюк", "цукат", "семечк", "семена", "тыквенное семя", "подсолнечное семя", "лен", "чиа", "кунжут", "мак" },
                ["Консервы"] = new[] { "консерв", "тушенк", "паштет", "икра", "горошк консервир", "кукуруз консервир", "фасол консервир", "оливк", "маслин", "корнишон", "огурц маринован", "помидор маринован", "гриб маринован", "лечо", "аджика", "хреновина", "рыбные консервы", "мясные консервы", "сгущенка", "варенье", "джем", "повидло", "мед", "сироп", "соус консервированный" },
                ["Замороженные продукты"] = new[] { "заморожен", "морожен", "фри", "пельмен", "вареник", "блинчик", "пицца", "овощ заморожен", "фрукт заморожен", "ягода заморожен", "рыба заморожен", "мясо заморожен", "полуфабрикат", "готовый завтрак", "хлопья заморожен", "тесто", "корж", "крем" },
                ["Сладости"] = new[] { "шоколад", "конфет", "печенье", "торт", "пирожное", "зефир", "мармелад", "пастила", "халва", "лукум", "щербет", "грильяж", "козинак", "шоколадная паста", "арахисовая паста", "нутелла", "сникерс", "марс", "твикс", "баунти", "кетчуп", "майонез", "горчица", "соус", "сироп", "мед", "варенье", "джем", "повидло" }
            };
            foreach (var category in categories)
            {
                if (category.Value.Any(keyword => lowerName.Contains(keyword)))
                    return category.Key;
            }
            return "Прочее";
        }

        public async Task<bool> RemoveFromShoppingList(int itemId)
        {
            using var dbContext = _factory.CreateDataContext();
            var affectedRows = await dbContext.ShoppingList
                .Where(item => item.Id == itemId)
                .DeleteAsync();
            return affectedRows > 0;
        }

        public async Task<bool> TogglePurchasedStatus(int itemId, long userId)
        {
            using var dbContext = _factory.CreateDataContext();

            var item = await dbContext.ShoppingList
                .FirstOrDefaultAsync(i => i.Id == itemId && i.UserId == userId);

            if (item == null)
            {
                return false;
            }

            item.IsPurchased = !item.IsPurchased;

            var affectedRows = await dbContext.ShoppingList
                .Where(i => i.Id == itemId && i.UserId == userId)
                .Set(i => i.IsPurchased, item.IsPurchased)
                .UpdateAsync();

            return affectedRows > 0;
        }

        public async Task<bool> ClearPurchasedItems(long userId)
        {
            using var dbContext = _factory.CreateDataContext();
            var affectedRows = await dbContext.ShoppingList
                .Where(item => item.UserId == userId && item.IsPurchased)
                .DeleteAsync();
            return affectedRows > 0;
        }

        private ShoppingListItem MapFromModel(ShoppingListItemModel model)
        {
            return new ShoppingListItem
            {
                Id = model.Id,
                UserId = model.UserId,
                IngredientName = model.IngredientName,
                Quantity = model.Quantity,
                Category = model.Category,
                IsPurchased = model.IsPurchased,
                CreatedAt = model.CreatedAt,
                RecipeId = model.RecipeId
            };
        }

        private ShoppingListItemModel MapToModel(ShoppingListItem entity)
        {
            return new ShoppingListItemModel
            {
                Id = entity.Id,
                UserId = entity.UserId,
                IngredientName = entity.IngredientName,
                Quantity = entity.Quantity,
                Category = entity.Category,
                IsPurchased = entity.IsPurchased,
                CreatedAt = entity.CreatedAt,
                RecipeId = entity.RecipeId
            };
        }
        public async Task<bool> AddCustomItem(long userId, string ingredientName, string quantity = null)
        {
            using var dbContext = _factory.CreateDataContext();

            var existing = await dbContext.ShoppingList
                .FirstOrDefaultAsync(item => item.UserId == userId &&
                                           item.IngredientName.ToLower() == ingredientName.Trim().ToLower() &&
                                           !item.IsPurchased);

            if (existing != null)
            {
                existing.Quantity = string.IsNullOrEmpty(quantity) ? existing.Quantity : quantity.Trim();
                existing.Category = GetIngredientCategory(ingredientName);
                await dbContext.UpdateAsync(existing);
                return true;
            }

            var shoppingItem = new ShoppingListItemModel
            {
                UserId = userId,
                IngredientName = ingredientName.Trim(),
                Quantity = quantity?.Trim(),
                Category = GetIngredientCategory(ingredientName),
                CreatedAt = DateTime.UtcNow,
                IsPurchased = false
            };

            await dbContext.InsertAsync(shoppingItem);
            return true;
        }

        public async Task<List<string>> GetIngredientSuggestions(long userId, string query)
        {
            using var dbContext = _factory.CreateDataContext();

            var suggestions = await dbContext.ShoppingList
                .Where(item => item.UserId == userId &&
                              item.IngredientName.ToLower().Contains(query.ToLower()))
                .Select(item => item.IngredientName)
                .Distinct()
                .Take(10)
                .ToListAsync();

            return suggestions;
        }
        public async Task<bool> ClearAllItems(long userId)
        {
            using var dbContext = _factory.CreateDataContext();

            var affectedRows = await dbContext.ShoppingList
                .Where(item => item.UserId == userId)
                .DeleteAsync();

            return affectedRows > 0;
        }
    }
}
