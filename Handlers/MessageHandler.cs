using System;
using System.Text;
using System.Threading.Tasks;
using FoodPlannerBot.Core.Entities;
using FoodPlannerBot.Core.Entities.FoodPlannerBot.Core.Entities;
using FoodPlannerBot.Helpers;
using FoodPlannerBot.Services;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;
using User = FoodPlannerBot.Core.Entities.User;

namespace FoodPlannerBot.Handlers
{
    public class MessageHandler
    {
        private readonly ITelegramBotClient _botClient;
        private readonly UserService _userService;
        private readonly ILogger<MessageHandler> _logger;
        private readonly RecipeService _recipeService;
        private readonly MealPlanService _mealPlanService;
        private readonly ShoppingListService _shoppingListService;

        public MessageHandler(ITelegramBotClient botClient,
            UserService userService,
            RecipeService recipeService,
            MealPlanService mealPlanService,
            ShoppingListService shoppingListService,
            ILogger<MessageHandler> logger)
        {
            _botClient = botClient;
            _userService = userService;
            _recipeService = recipeService;
            _mealPlanService = mealPlanService;
            _shoppingListService = shoppingListService;
            _logger = logger;
        }

        public async Task HandleMessageAsync(Message message)
        {
            if (message == null || message.Type != MessageType.Text)
                return;

            var chatId = message.Chat.Id;
            var text = message.Text;

            _logger.LogInformation("Получено сообщение от {ChatId}, текст: {Text}", chatId, text);

            try
            {
                if (text.StartsWith("/"))
                {
                    await HandleCommand(chatId, text, message.Chat.FirstName);
                    return;
                }

                var user = await _userService.GetUser(chatId);
                if (user == null)
                {
                    _logger.LogInformation("Создан новый пользователь для чата {ChatId}", chatId);
                    user = await _userService.GetOrCreateUser(chatId, message.Chat.FirstName,
                        message.Chat.LastName, message.Chat.Username);

                    var welcomeMessage = MessageHelper.GetWelcomeMessage(user.FirstName, false);
                    var hasConfiguredMeals = false;

                    await _botClient.SendMessage(
                        chatId: chatId,
                        text: welcomeMessage,
                        replyMarkup: KeyboardHelper.GetMainMenuKeyboard(hasConfiguredMeals));

                    return;
                }

                await HandleUserState(chatId, text, user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка обработки сообщения от {ChatId}", chatId);
                await _botClient.SendMessage(chatId, "❌ Произошла ошибка при обработке сообщения");
            }
        }

        private async Task HandleUserState(long chatId, string text, User user)
        {
            _logger.LogDebug("Обработка состояния {State} для пользователя {ChatId}", user.State, chatId);
            if (text == "/cancel")
            {
                await HandleCancelCommand(chatId);
                return;
            }
            var mainMenuOptions = new List<string>
            {
                "🍽 Настроить приемы пищи",
                "📋 Мои приемы пищи",
                "➕ Добавить прием пищи",
                "⏰ Напоминания",
                "🍳 Рецепты",
                "📅 Добавить в план",
                "👀 Посмотреть план",
                "🛒 Список покупок",
                "◀️ Назад",
                "◀️ В меню"
            };

            if (mainMenuOptions.Contains(text))
            {
                await _userService.UpdateUserState(chatId, "main");
                await HandleMainMenu(chatId, text, user);
                return;
            }

            switch (user.State)
            {
                case "waiting_meal_count":
                    await HandleMealCountInput(chatId, text);
                    break;
                case "waiting_meal_time":
                    await HandleMealTimeInput(chatId, text);
                    break;
                case "waiting_meal_name":
                    await HandleMealNameInput(chatId, text);
                    break;
                case "waiting_edit_time":
                    await HandleEditTimeInput(chatId, text);
                    break;
                case "waiting_edit_name":
                    await HandleEditNameInput(chatId, text);
                    break;
                case "waiting_reminder_time":
                    await HandleIndividualReminderTimeInput(chatId, text);
                    break;
                case "waiting_reminder_time_all":
                    await HandleReminderTimeInput(chatId, text);
                    break;
                case "waiting_recipe_search":
                    await HandleRecipeSearchInput(chatId, text);
                    break;
                case "waiting_meal_plan_date":
                    await HandleMealPlanDateInput(chatId, text);
                    break;
                case "waiting_meal_plan_meal_type":
                    await HandleMealPlanMealTypeInput(chatId, text);
                    break;
                case "waiting_meal_plan_recipe_selection":
                    await HandleMealPlanRecipeSelectionInput(chatId, text);
                    break;
                case "waiting_meal_plan_recipe_search":
                    await HandleMealPlanRecipeSearchInput(chatId, text);
                    break;
                case "waiting_view_plan_date":
                    await HandleViewPlanDateInput(chatId, text);
                    break;
                case "waiting_custom_ingredient":
                    await HandleCustomIngredientInput(chatId, text);
                    break;
                case "waiting_ingredient_quantity":
                    await HandleIngredientQuantityInput(chatId, text);
                    break;
                case "waiting_recipe_search_shopping":
                    await HandleRecipeSearchForShopping(chatId, text);
                    break;
                case "waiting_recipe_selection_shopping":
                    await HandleRecipeSelectionForShopping(chatId, text);
                    break;
                case "shopping_management":
                    await HandleShoppingManagementState(chatId, text, user);
                    break;
                default:
                    await HandleMainMenu(chatId, text, user);
                    break;
            }
        }

        private async Task HandleCommand(long chatId, string command, string firstName)
        {
            _logger.LogInformation("Команда {Command} в процессе от {ChatId}", command, chatId);

            switch (command.ToLower())
            {
                case "/start":
                    await HandleStartCommand(chatId, firstName);
                    break;
                case "/info":
                    await HandleInfoCommand(chatId);
                    break;
                case "/help":
                    await HandleHelpCommand(chatId);
                    break;
                case "/reset":
                    await HandleResetCommand(chatId);
                    break;
                case "/addmeal":
                    await HandleAddMealCommand(chatId);
                    break;
                case "/meals":
                    await HandleMealsCommand(chatId);
                    break;
                case "/plan":
                    await HandleMealPlanCommand(chatId);
                    break;
                case "/recipes":
                    await HandleRecipesCommand(chatId);
                    break;
                case "/shopping":
                    await HandleShoppingListManagement(chatId);
                    break;
                case "/reminders":
                    await HandleRemindersCommand(chatId);
                    break;
                case "/cancel":
                    await HandleCancelCommand(chatId);
                    break;
                default:
                    _logger.LogWarning("Неизвестная команда {Command} от {ChatId}", command, chatId);
                    await _botClient.SendMessage(chatId, "❌ Неизвестная команда. Используйте /help для списка команд.");
                    break;
            }
        }

        private async Task HandleStartCommand(long chatId, string firstName)
        {
            try
            {
                var user = await _userService.GetUser(chatId);
                bool hasConfiguredMeals = false;

                if (user == null)
                {
                    user = await _userService.GetOrCreateUser(chatId, firstName, null, null);
                    _logger.LogInformation("Создан новый пользователь {ChatId}", chatId);
                    hasConfiguredMeals = false;
                }
                else
                {
                    hasConfiguredMeals = await _userService.HasUserConfiguredMeals(chatId);
                }

                var welcomeMessage = MessageHelper.GetWelcomeMessage(MessageHelper.EscapeHtml(firstName), hasConfiguredMeals);

                await _botClient.SendMessage(
                    chatId: chatId,
                    text: welcomeMessage,
                    replyMarkup: KeyboardHelper.GetMainMenuKeyboard(hasConfiguredMeals),
                    parseMode: ParseMode.Html);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка в команде Start для {ChatId}", chatId);
                await _botClient.SendMessage(chatId, "❌ Ошибка при запуске бота");
            }
        }

        private async Task HandleInfoCommand(long chatId)
        {
            try
            {
                var user = await _userService.GetUser(chatId);
                if (user == null)
                {
                    await _botClient.SendMessage(chatId, "❌ Сначала запустите бота командой /start");
                    return;
                }

                var mealTimes = await _userService.GetUserMealTimes(chatId);
                var activeReminders = mealTimes.Count(m => m.IsActive);
                var todayPlan = await _mealPlanService.GetUserMealPlan(user.Id, DateOnly.FromDateTime(DateTime.Today));
                var shoppingList = await _shoppingListService.GetUserShoppingList(user.Id);
                var pendingItems = shoppingList.Count(i => !i.IsPurchased);

                var infoMessage = $"📊 <b>Информация о вашем аккаунте:</b>\n\n";
                infoMessage += $"👤 <b>Имя:</b> {user.FirstName}\n";
                infoMessage += $"📅 <b>Дата регистрации:</b> {user.RegistrationDate:dd.MM.yyyy}\n";
                infoMessage += $"🍽 <b>Приемов пищи:</b> {mealTimes.Count}\n";
                infoMessage += $"🔔 <b>Активных напоминаний:</b> {activeReminders}\n";
                infoMessage += $"📅 <b>Планов на сегодня:</b> {todayPlan.Count}\n";
                infoMessage += $"🛒 <b>Некупленных товаров:</b> {pendingItems}\n";
                infoMessage += $"📱 <b>ID чата:</b> {chatId}";

                await _botClient.SendMessage(chatId, infoMessage, parseMode: ParseMode.Html);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка в команде Info для {ChatId}", chatId);
                await _botClient.SendMessage(chatId, "❌ Ошибка при получении информации");
            }
        }

        private async Task HandleHelpCommand(long chatId)
        {
            var helpMessage = "<b>🍏 Food Planner Bot - ваш помощник в планировании питания!</b>\n\n" +
                             "<b>📋 Основные функции:</b>\n" +
                             "• 🍽 Планирование приемов пищи\n" +
                             "• 📅 Составление плана питания\n" +
                             "• 🍳 База рецептов\n" +
                             "• 🛒 Умный список покупок\n" +
                             "• ⏰ Напоминания о приемах пищи\n\n" +

                             "<b>📝 Основные команды:</b>\n" +
                             "/start - запуск бота\n" +
                             "/info - информация о вашем аккаунте\n" +
                             "/help - справка\n" +
                             "/meals - управление приемами пищи\n" +
                             "/plan - управление планом питания\n" +
                             "/recipes - поиск рецептов\n" +
                             "/shopping - список покупок\n" +
                             "/reminders - управление напоминаниями\n" +
                             "/reset - сброс настроек\n" +
                             "/cancel - отмена текущего действия\n\n" +

                             "<b>💡 Советы:</b>\n" +
                             "• Используйте кнопки меню для удобной навигации\n" +
                             "• Настройте приемы пищи для персонализированных напоминаний\n" +
                             "• Добавляйте рецепты в план питания на несколько дней вперед\n" +
                             "• Используйте список покупок для отслеживания необходимых ингредиентов";

            await _botClient.SendMessage(chatId, helpMessage, parseMode: ParseMode.Html);
        }

        private async Task HandleResetCommand(long chatId)
        {
            try
            {
                var user = await _userService.GetUser(chatId);
                if (user == null)
                {
                    await _botClient.SendMessage(chatId, "❌ Пользователь не найден");
                    return;
                }

                var mealTimes = await _userService.GetUserMealTimes(chatId);

                if (mealTimes.Count == 0)
                {
                    await _botClient.SendMessage(chatId, "ℹ️ У вас нет настроенных приемов пищи для сброса.");
                    return;
                }

                await _userService.SetUserTempData(chatId, "reset_user_firstname", user.FirstName);

                await _botClient.SendMessage(
                    chatId: chatId,
                    text: "⚠️ Вы уверены, что хотите сбросить все настройки?\nЭто удалит все приемы пищи и напоминания.",
                    replyMarkup: KeyboardHelper.GetConfirmationKeyboard("reset", "all"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка в команде Reset для {ChatId}", chatId);
                await _botClient.SendMessage(chatId, "❌ Ошибка при обработке сброса");
            }
        }

        private async Task HandleAddMealCommand(long chatId)
        {
            var user = await _userService.GetUser(chatId);
            if (user == null)
            {
                await _botClient.SendMessage(chatId, "❌ Сначала запустите бота командой /start");
                return;
            }

            await AskForMealName(chatId);
        }

        private async Task HandleMealsCommand(long chatId)
        {
            var user = await _userService.GetUser(chatId);
            if (user == null)
            {
                await _botClient.SendMessage(chatId, "❌ Сначала запустите бота командой /start");
                return;
            }

            await ShowMealTimes(chatId);
        }

        private async Task HandleRemindersCommand(long chatId)
        {
            var user = await _userService.GetUser(chatId);
            if (user == null)
            {
                await _botClient.SendMessage(chatId, "❌ Сначала запустите бота командой /start");
                return;
            }

            await ShowRemindersSettings(chatId);
        }

        private async Task HandleCancelCommand(long chatId)
        {
            var user = await _userService.GetUser(chatId);
            if (user == null)
            {
                await _botClient.SendMessage(chatId, "❌ Сначала запустите бота командой /start");
                return;
            }

            await _userService.RemoveUserTempData(chatId, "editing_meal_index");
            await _userService.RemoveUserTempData(chatId, "new_meal_name");
            await _userService.RemoveUserTempData(chatId, "selected_date");
            await _userService.RemoveUserTempData(chatId, "selected_meal_type");
            await _userService.RemoveUserTempData(chatId, "found_recipes");
            await _userService.UpdateUserState(chatId, "main");

            await _botClient.SendMessage(
                chatId: chatId,
                text: "✅ Текущее действие отменено.",
                replyMarkup: new ReplyKeyboardRemove());

            await SendMainMenu(chatId, user);
        }

        private async Task HandleMainMenu(long chatId, string text, User user)
        {
            if (text == "◀️ Назад" || text == "/cancel")
            {
                await HandleCancelCommand(chatId);
                return;
            }

            switch (text)
            {
                case "🍽 Настроить приемы пищи":
                    var hasMeals = await _userService.HasUserConfiguredMeals(chatId);
                    if (hasMeals)
                    {
                        await _botClient.SendMessage(chatId,
                            "⚠️ У вас уже настроены приемы пищи. Используйте '➕ Добавить прием пищи' для добавления новых.");
                        await SendMainMenu(chatId, user);
                        return;
                    }
                    await AskForMealCount(chatId);
                    break;
                case "📋 Мои приемы пищи":
                    await ShowMealTimes(chatId);
                    break;
                case "➕ Добавить прием пищи":
                    await AskForMealName(chatId);
                    break;
                case "⏰ Напоминания":
                    await ShowRemindersSettings(chatId);
                    break;
                case "🍳 Рецепты":
                    await HandleRecipesCommand(chatId);
                    break;
                case "➕ Добавить вручную":
                    await HandleAddCustomIngredient(chatId);
                    break;
                case "🍳 Добавить из рецепта":
                    await HandleAddFromRecipe(chatId);
                    break;
                case "📋 Посмотреть список":
                    await HandleViewShoppingList(chatId);
                    break;
                case "◀️ В меню":
                    await HandleCancelCommand(chatId);
                    break;
                case "📅 Добавить в план":
                    await HandleMealPlanCommand(chatId);
                    break;
                case "👀 Посмотреть план":
                    await HandleViewMealPlanCommand(chatId);
                    break;
                case "🛒 Список покупок":
                    await HandleShoppingListManagement(chatId);
                    break;
                default:
                    if (user.State != "main")
                    {
                        await _botClient.SendMessage(chatId, "❌ Завершите текущее действие или используйте /cancel для отмены");
                    }
                    else
                    {
                        await _botClient.SendMessage(chatId, "Выберите действие из меню:");
                    }
                    break;
            }
        }

        private async Task AskForMealCount(long chatId)
        {
            await _userService.UpdateUserState(chatId, "waiting_meal_count");

            await _botClient.SendMessage(
                chatId: chatId,
                text: "Сколько приемов пищи в день у вас обычно бывает?",
                replyMarkup: KeyboardHelper.GetMealCountKeyboard());
        }

        private async Task HandleMealCountInput(long chatId, string text)
        {
            if (text == "/cancel")
            {
                await HandleCancelCommand(chatId);
                return;
            }

            if (int.TryParse(text, out int count) && count >= 1 && count <= 8)
            {
                await _userService.UpdateUserState(chatId, "main");

                await _botClient.SendMessage(
                    chatId: chatId,
                    text: $"Отлично! Теперь настроим {count} приемов пищи.",
                    replyMarkup: new ReplyKeyboardRemove());

                await SetupDefaultMealTimes(chatId, count);
            }
            else
            {
                await _botClient.SendMessage(chatId, "Пожалуйста, введите число от 1 до 8:");
            }
        }

        private async Task SetupDefaultMealTimes(long chatId, int count)
        {
            var user = await _userService.GetUser(chatId);
            if (user == null) return;

            var currentMealTimes = await _userService.GetUserMealTimes(chatId);

            for (int i = currentMealTimes.Count - 1; i >= 0; i--)
            {
                await _userService.RemoveMealTime(chatId, i);
            }

            var defaultMeals = new[] { "Завтрак", "Обед", "Ужин", "Перекус", "Полдник", "Кофе-брэйк", "Перекус", "Перекус" };
            var defaultTimes = new[]
            {
                TimeSpan.FromHours(8),  TimeSpan.FromHours(13), TimeSpan.FromHours(19),
                TimeSpan.FromHours(11), TimeSpan.FromHours(16), TimeSpan.FromHours(10),
                TimeSpan.FromHours(15), TimeSpan.FromHours(18)
            };

            for (int i = 0; i < count; i++)
            {
                var mealTime = new MealTime
                {
                    Name = defaultMeals[i],
                    Time = defaultTimes[i]
                };
                await _userService.AddMealTime(chatId, mealTime);
            }

            await ShowMealTimes(chatId);
            await SendMainMenu(chatId, user);
        }

        private async Task ShowMealTimes(long chatId)
        {
            try
            {
                var mealTimes = await _userService.GetUserMealTimes(chatId);
                var message = MessageHelper.EscapeHtml(MessageHelper.GetMealTimesMessage(mealTimes));

                await _botClient.SendMessage(
                    chatId: chatId,
                    text: message,
                    replyMarkup: KeyboardHelper.GetMealTimesKeyboard(mealTimes),
                    parseMode: ParseMode.Html);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка показа приемов пищи для {ChatId}", chatId);
                await _botClient.SendMessage(
                    chatId: chatId,
                    text: ("❌ Ошибка при загрузке приемов пищи"),
                    parseMode: ParseMode.Html);
            }
        }

        private async Task AskForMealName(long chatId)
        {
            await _userService.UpdateUserState(chatId, "waiting_meal_name");

            await _botClient.SendMessage(
                chatId: chatId,
                text: "Введите название приема пищи:",
                replyMarkup: KeyboardHelper.GetBackKeyboard());
        }

        private async Task HandleMealNameInput(long chatId, string text)
        {
            if (text == "◀️ Назад")
            {
                await _userService.UpdateUserState(chatId, "main");
                var user = await _userService.GetUser(chatId);
                await SendMainMenu(chatId, user);
                return;
            }

            await _userService.SetUserTempData(chatId, "new_meal_name", text);
            await _userService.UpdateUserState(chatId, "waiting_meal_time");

            await _botClient.SendMessage(
                chatId: chatId,
                text: $"Теперь введите время для '{text}' в формате ЧЧ:MM (например, 08:30):");
        }

        private async Task HandleMealTimeInput(long chatId, string text)
        {
            try
            {
                if (text == "/cancel")
                {
                    await HandleCancelCommand(chatId);
                    return;
                }

                if (text == "◀️ Назад")
                {
                    await _userService.UpdateUserState(chatId, "waiting_meal_name");
                    await AskForMealName(chatId);
                    return;
                }

                if (TimeSpan.TryParse(text, out var time))
                {
                    var mealName = await _userService.GetUserTempData(chatId, "new_meal_name") as string;

                    var mealTimes = await _userService.GetUserMealTimes(chatId);
                    if (mealTimes.Any(m => m.Time == time))
                    {
                        await _botClient.SendMessage(chatId, MessageHelper.GetTimeConflictMessage(time));
                        return;
                    }

                    var mealTime = new MealTime
                    {
                        Name = mealName ?? "Новый прием",
                        Time = time
                    };

                    if (await _userService.AddMealTime(chatId, mealTime))
                    {
                        _logger.LogInformation("Прием пищи {MealName} добавлен для {ChatId} в {Time}",
                           mealTime.Name, chatId, mealTime.Time);

                        await _userService.RemoveUserTempData(chatId, "new_meal_name");
                        await _userService.UpdateUserState(chatId, "main");

                        var user = await _userService.GetUser(chatId);
                        var hasConfiguredMeals = await _userService.HasUserConfiguredMeals(chatId);

                        await _botClient.SendMessage(
                            chatId: chatId,
                            text: MessageHelper.GetMealAddedMessage(mealName ?? "Новый прием", time),
                            replyMarkup: KeyboardHelper.GetMainMenuKeyboard(hasConfiguredMeals));
                    }
                    else
                    {
                        await _botClient.SendMessage(chatId, MessageHelper.GetTimeConflictMessage(time));
                    }
                }
                else
                {
                    await _botClient.SendMessage(chatId, "Неверный формат времени. Введите в формате ЧЧ:MM:");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка обработки ввода времени приема пищи для {ChatId}", chatId);
                await _botClient.SendMessage(chatId, "❌ Ошибка при добавлении приема пищи");
            }
        }

        private async Task HandleEditTimeInput(long chatId, string text)
        {
            try
            {
                if (text == "◀️ Назад")
                {
                    await _userService.UpdateUserState(chatId, "main");
                    var user = await _userService.GetUser(chatId);
                    await SendMainMenu(chatId, user);
                    return;
                }

                var escapedText = MessageHelper.EscapeHtml(text);

                if (!TimeSpan.TryParse(text, out var newTime))
                {
                    await _botClient.SendMessage(
                        chatId: chatId,
                        text: MessageHelper.EscapeHtml("❌ Неверный формат времени. Введите время в формате ЧЧ:MM:"),
                        parseMode: ParseMode.Html);
                    return;
                }

                var mealIndexObj = await _userService.GetUserTempData(chatId, "editing_meal_index");
                if (mealIndexObj == null || !(mealIndexObj is int mealIndex))
                {
                    await _botClient.SendMessage(
                        chatId: chatId,
                        text: MessageHelper.EscapeHtml("❌ Ошибка: не найден редактируемый прием пищи"),
                        parseMode: ParseMode.Html);
                    await _userService.UpdateUserState(chatId, "main");
                    return;
                }

                var mealTimes = await _userService.GetUserMealTimes(chatId);
                if (mealIndex < 0 || mealIndex >= mealTimes.Count)
                {
                    await _botClient.SendMessage(
                        chatId: chatId,
                        text:MessageHelper.EscapeHtml("❌ Ошибка: прием пищи не найден"),
                        parseMode: ParseMode.Html);
                    await _userService.UpdateUserState(chatId, "main");
                    return;
                }

                var currentMeal = mealTimes[mealIndex];

                if (mealTimes.Where((m, i) => i != mealIndex).Any(m => m.Time == newTime))
                {
                    await _userService.RemoveUserTempData(chatId, "editing_meal_index");

                    await _botClient.SendMessage(
                        chatId: chatId,
                        text: MessageHelper.EscapeHtml($"❌ Время {newTime:hh\\:mm} уже занято другим приемом пищи."),
                        parseMode: ParseMode.Html);

                    await ShowMealTimes(chatId);

                    return;
                }

                if (await _userService.UpdateMealTime(chatId, mealIndex, currentMeal.Name, newTime))
                {
                    await _userService.RemoveUserTempData(chatId, "editing_meal_index");
                    await ShowMealTimes(chatId);
                    await _userService.UpdateUserState(chatId, "main");
                    await SendMainMenu(chatId, await _userService.GetUser(chatId));
                }
                else
                {
                    await _botClient.SendMessage(
                        chatId: chatId,
                        text: MessageHelper.EscapeHtml("❌ Не удалось изменить время. Попробуйте снова."),
                        parseMode: ParseMode.Html);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка редактирования времени для пользователя {ChatId}", chatId);
                await _botClient.SendMessage(
                    chatId: chatId,
                    text: MessageHelper.EscapeHtml("❌ Произошла ошибка при изменении времени. Попробуйте снова."),
                    parseMode: ParseMode.Html);

                await _userService.UpdateUserState(chatId, "main");
                await SendMainMenu(chatId, await _userService.GetUser(chatId));
            }
        }

        private async Task HandleEditNameInput(long chatId, string text)
        {
            try
            {
                if (text == "◀️ Назад")
                {
                    await _userService.UpdateUserState(chatId, "main");
                    var user = await _userService.GetUser(chatId);
                    await SendMainMenu(chatId, user);
                    return;
                }

                var escapedText = MessageHelper.EscapeHtml(text);

                if (string.IsNullOrWhiteSpace(text) || text.Length > 50)
                {
                    await _botClient.SendMessage(
                        chatId: chatId,
                        text: MessageHelper.EscapeHtml("❌ Название не может быть пустым или длиннее 50 символов."),
                        parseMode: ParseMode.Html);
                    return;
                }

                var mealIndexObj = await _userService.GetUserTempData(chatId, "editing_meal_index");
                if (mealIndexObj == null || !(mealIndexObj is int mealIndex))
                {
                    await _botClient.SendMessage(
                        chatId: chatId,
                        text: MessageHelper.EscapeHtml("❌ Ошибка: не найден редактируемый прием пищи"),
                        parseMode: ParseMode.Html);
                    await _userService.UpdateUserState(chatId, "main");
                    return;
                }

                var mealTimes = await _userService.GetUserMealTimes(chatId);
                if (mealIndex < 0 || mealIndex >= mealTimes.Count)
                {
                    await _botClient.SendMessage(
                        chatId: chatId,
                        text: MessageHelper.EscapeHtml("❌ Ошибка: прием пищи не найден"),
                        parseMode: ParseMode.Html);
                    await _userService.UpdateUserState(chatId, "main");
                    return;
                }

                var currentMeal = mealTimes[mealIndex];

                if (await _userService.UpdateMealTime(chatId, mealIndex, text, currentMeal.Time))
                {
                    await _userService.RemoveUserTempData(chatId, "editing_meal_index");
                    await ShowMealTimes(chatId);
                    await _userService.UpdateUserState(chatId, "main");
                    await SendMainMenu(chatId, await _userService.GetUser(chatId));
                }
                else
                {
                    await _botClient.SendMessage(
                        chatId: chatId,
                        text: MessageHelper.EscapeHtml("❌ Не удалось изменить название. Попробуйте снова."),
                        parseMode: ParseMode.Html);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка редактирования названия для пользователя {ChatId}", chatId);
                await _botClient.SendMessage(
                    chatId: chatId,
                    text:MessageHelper.EscapeHtml("❌ Произошла ошибка при изменении названия. Попробуйте снова."),
                    parseMode: ParseMode.Html);

                await _userService.UpdateUserState(chatId, "main");
                await SendMainMenu(chatId, await _userService.GetUser(chatId));
            }
        }

        private async Task ShowRemindersSettings(long chatId)
        {
            await _botClient.SendMessage(
                chatId: chatId,
                text: MessageHelper.GetRemindersMessage(),
                replyMarkup: KeyboardHelper.GetRemindersKeyboard());
        }

        private async Task HandleIndividualReminderTimeInput(long chatId, string text)
        {
            if (text == "◀️ Назад")
            {
                await _userService.UpdateUserState(chatId, "main");
                await _userService.RemoveUserTempData(chatId, "editing_reminder_meal_index");
                var mealIndexObj = await _userService.GetUserTempData(chatId, "editing_reminder_meal_index");
                if (mealIndexObj is int mealIndex)
                {
                    var mealTimes = await _userService.GetUserMealTimes(chatId);
                    if (mealIndex >= 0 && mealIndex < mealTimes.Count)
                    {
                        var meal = mealTimes[mealIndex];

                        await _botClient.SendMessage(
                            chatId: chatId,
                            text: MessageHelper.GetSingleMealDetailsMessage(meal),
                            replyMarkup: KeyboardHelper.GetEditSingleMealKeyboard(mealIndex));
                    }
                }
                await SendMainMenu(chatId, await _userService.GetUser(chatId));
                return;
            }

            if (int.TryParse(text, out int minutes) && minutes >= 0 && minutes <= 120)
            {
                var mealIndexObj = await _userService.GetUserTempData(chatId, "editing_reminder_meal_index");
                if (mealIndexObj is int mealIndex)
                {
                    var mealTimes = await _userService.GetUserMealTimes(chatId);
                    if (mealIndex < mealTimes.Count)
                    {
                        var meal = mealTimes[mealIndex];
                        var remindAtTime = minutes == 0;

                        if (await _userService.UpdateMealTimeReminderSettings(chatId, mealIndex, minutes, remindAtTime))
                        {
                            await _userService.RemoveUserTempData(chatId, "editing_reminder_meal_index");
                            await _userService.UpdateUserState(chatId, "main");

                            await _botClient.SendMessage(
                                chatId: chatId,
                                text: MessageHelper.GetReminderSetMessage(meal.Name, minutes),
                                replyMarkup: KeyboardHelper.GetMainMenuKeyboard(true));
                            
                        }
                        else
                        {
                            await _botClient.SendMessage(chatId, "❌ Не удалось установить напоминание");
                        }
                    }
                }
            }
            else
            {
                await _botClient.SendMessage(chatId, "❌ Введите число от 0 до 120 или выполните /cancel для отмены:");
            }
        }
        private async Task HandleReminderTimeInput(long chatId, string text)
        {
            try
            {
                if (text == "/cancel")
                {
                    await HandleCancelCommand(chatId);
                    return;
                }

                if (text == "◀️ Назад")
                {
                    await _userService.UpdateUserState(chatId, "main");
                    await _botClient.SendMessage(chatId, "Возврат в главное меню", replyMarkup: new ReplyKeyboardRemove());

                    var user = await _userService.GetUser(chatId);
                    await SendMainMenu(chatId, user);
                    return;
                }

                if (text == "0 (в момент события)")
                {
                    text = "0";
                }

                if (int.TryParse(text, out int minutes) && minutes >= 0 && minutes <= 120)
                {
                    var success = await _userService.SetReminderTimeForAllMeals(chatId, minutes);

                    if (success)
                    {
                        var message = minutes == 0
                            ? "🔔 Напоминания установлены в момент события для всех приемов пищи"
                            : $"⏰ Напоминания установлены за {minutes} минут для всех приемов пищи";

                        await _botClient.SendMessage(chatId, message, replyMarkup: new ReplyKeyboardRemove());
                        await _userService.UpdateUserState(chatId, "main");

                        var user = await _userService.GetUser(chatId);
                        await SendMainMenu(chatId, user);
                    }
                    else
                    {
                        await _botClient.SendMessage(chatId, "❌ Не удалось изменить настройки напоминаний. Попробуйте позже.");
                    }
                }
                else
                {
                    await _botClient.SendMessage(chatId, "❌ Введите число от 0 до 120 или используйте /cancel для отмены:");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка в обработчике напоминаний для {ChatId}", chatId);
                await _botClient.SendMessage(chatId, "❌ Произошла ошибка при обработке запроса");
                await _userService.UpdateUserState(chatId, "main");
            }
        }

        private async Task SendMainMenu(long chatId, User user = null)
        {
            try
            {
                user ??= await _userService.GetUser(chatId);
                if (user == null) return;

                var hasConfiguredMeals = await _userService.HasUserConfiguredMeals(chatId);
                var safeFirstName = MessageHelper.EscapeHtml(user.FirstName);
                var message = $"Главное меню, {safeFirstName}!";
                message = "👋 " + message;

                await _botClient.SendMessage(
                    chatId: chatId,
                    text: message,
                    replyMarkup: KeyboardHelper.GetMainMenuKeyboard(hasConfiguredMeals),
                    parseMode: ParseMode.Html);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка отправки главного меню для {ChatId}", chatId);
            }
        }
        private async Task HandleRecipesCommand(long chatId)
        {
            await _userService.UpdateUserState(chatId, "waiting_recipe_search");

            await _botClient.SendMessage(
                chatId: chatId,
                text: "🔍 Введите название рецепта для поиска:",
                replyMarkup: KeyboardHelper.GetBackKeyboard());
        }
        private async Task HandleMealPlanCommand(long chatId)
        {
            await _userService.UpdateUserState(chatId, "waiting_meal_plan_date");

            await _botClient.SendMessage(
                chatId: chatId,
                text: "📅 Выберите дату для планирования:",
                replyMarkup: KeyboardHelper.GetDateSelectionKeyboard());
        }
        
        private async Task HandleRecipeSearchInput(long chatId, string text)
        {
            if (text == "◀️ Назад")
            {
                await _userService.UpdateUserState(chatId, "main");
                await SendMainMenu(chatId, await _userService.GetUser(chatId));
                return;
            }

            var recipes = await _recipeService.SearchRecipes(text);
            await _userService.SetUserTempData(chatId, "found_recipes", recipes);

            if (recipes == null || recipes.Count == 0)
            {
                await _botClient.SendMessage(chatId, "🔍 Рецепты не найдены. Попробуйте другой запрос:");
                return;
            }
            foreach (var recipe in recipes.Take(5))
            {
                var message = FormatRecipeDetails(recipe);

                await _botClient.SendMessage(
                    chatId: chatId,
                    text: message,
                    replyMarkup: KeyboardHelper.GetRecipeActionsKeyboard(recipes.IndexOf(recipe)),
                    parseMode: ParseMode.Html);
            }

            await _userService.UpdateUserState(chatId, "main");
            await _botClient.SendMessage(
                chatId: chatId,
                text: "💡 Что хотите сделать дальше?",
                replyMarkup: KeyboardHelper.GetMainMenuKeyboard(true));
        }

        private async Task HandleMealPlanDateInput(long chatId, string text)
        {
            if (text == "◀️ Назад")
            {
                await _userService.UpdateUserState(chatId, "main");
                await SendMainMenu(chatId, await _userService.GetUser(chatId));
                return;
            }

            if (DateTime.TryParseExact(text, "dd.MM.yyyy", null, System.Globalization.DateTimeStyles.None, out var date))
            {
                await _userService.SetUserTempData(chatId, "selected_date", DateOnly.FromDateTime(date));
                await _userService.UpdateUserState(chatId, "waiting_meal_plan_recipe_search");
                await _botClient.SendMessage(
                    chatId: chatId,
                    text: "🔍 Введите название рецепта для поиска:",
                    replyMarkup: KeyboardHelper.GetBackKeyboard());
            }
            else
            {
                await _botClient.SendMessage(chatId, "❌ Неверный формат даты. Используйте формат ДД.ММ.ГГГГ:");
            }
        }
        private async Task HandleMealPlanMealTypeInput(long chatId, string text)
        {
            if (text == "◀️ Назад")
            {
                await _userService.UpdateUserState(chatId, "waiting_meal_plan_recipe_search");
                await _botClient.SendMessage(
                    chatId: chatId,
                    text: "🔍 Введите название рецепта для поиска:",
                    replyMarkup: KeyboardHelper.GetBackKeyboard());
                return;
            }

            var mealTypeMap = new Dictionary<string, string>
            {
                ["🍳 Завтрак"] = "breakfast",
                ["🍲 Обед"] = "lunch",
                ["🍽 Ужин"] = "dinner",
                ["🍰 Перекус"] = "snack"
            };

            if (mealTypeMap.TryGetValue(text, out var mealType))
            {
                await _userService.SetUserTempData(chatId, "selected_meal_type", mealType);
                var recipes = await _userService.GetUserTempData(chatId, "found_recipes_plan") as List<Recipe>;

                if (recipes == null || recipes.Count == 0)
                {
                    await _botClient.SendMessage(chatId, "❌ Рецепты не найдены. Начните поиск заново.");
                    await _userService.UpdateUserState(chatId, "main");
                    return;
                }

                var message = "🍳 Найденные рецепты:\n\n";
                for (int i = 0; i < Math.Min(recipes.Count, 5); i++)
                {
                    message += $"{i + 1}. {recipes[i].Title}\n";
                }

                await _botClient.SendMessage(chatId, message);
                await _userService.UpdateUserState(chatId, "waiting_meal_plan_recipe_selection");
                await _botClient.SendMessage(chatId, "📝 Введите номер рецепта для добавления в план:");
            }
            else
            {
                await _botClient.SendMessage(chatId, "❌ Пожалуйста, выберите тип приема пищи из меню:");
            }
        }

        private async Task HandleMealPlanRecipeSearchInput(long chatId, string text)
        {
            if (text == "◀️ Назад")
            {
                await _userService.UpdateUserState(chatId, "waiting_meal_plan_date");
                await _botClient.SendMessage(
                    chatId: chatId,
                    text: "📅 Выберите дату для планирования:",
                    replyMarkup: KeyboardHelper.GetDateSelectionKeyboard());
                return;
            }

            var recipes = await _recipeService.SearchRecipes(text);

            if (recipes == null || recipes.Count == 0)
            {
                await _botClient.SendMessage(chatId, "🔍 Рецепты не найдены. Попробуйте другой запрос:");
                return;
            }

            await _userService.SetUserTempData(chatId, "found_recipes_plan", recipes);
            await _userService.UpdateUserState(chatId, "waiting_meal_plan_meal_type");
            await _botClient.SendMessage(
                chatId: chatId,
                text: "📅 Выберите тип приема пищи:",
                replyMarkup: KeyboardHelper.GetMealTypesKeyboard());
        }
        private async Task HandleMealPlanRecipeSelectionInput(long chatId, string text)
        {
            if (text == "◀️ Назад")
            {
                await _userService.UpdateUserState(chatId, "waiting_meal_plan_meal_type");
                await _botClient.SendMessage(
                    chatId: chatId,
                    text: "📅 Выберите тип приема пищи:",
                    replyMarkup: KeyboardHelper.GetMealTypesKeyboard());
                return;
            }

            if (!int.TryParse(text, out int recipeNumber) || recipeNumber < 1)
            {
                await _botClient.SendMessage(chatId, "❌ Введите корректный номер рецепта:");
                return;
            }

            var recipes = await _userService.GetUserTempData(chatId, "found_recipes_plan") as List<Recipe>;
            var date = await _userService.GetUserTempData(chatId, "selected_date") as DateOnly?;
            var mealType = await _userService.GetUserTempData(chatId, "selected_meal_type") as string;

            if (recipes == null || date == null || mealType == null || recipeNumber > recipes.Count)
            {
                await _botClient.SendMessage(chatId, "❌ Ошибка данных. Начните заново.");
                await _userService.UpdateUserState(chatId, "main");
                return;
            }

            var selectedRecipe = recipes[recipeNumber - 1];
            var user = await _userService.GetUser(chatId);
            bool exists = await _mealPlanService.MealPlanExists(user.Id, date.Value, mealType);

            if (exists)
            {
                await _botClient.SendMessage(chatId, $"❌ На {date:dd.MM.yyyy} в прием пищи '{mealType}' уже запланирован рецепт.");
                await _userService.UpdateUserState(chatId, "main");
                return;
            }

            var mealPlan = new MealPlan
            {
                UserId = user.Id,
                Date = date.Value,
                RecipeId = selectedRecipe.Id,
                MealType = mealType
            };

            if (await _mealPlanService.AddToMealPlan(mealPlan))
            {
                await _botClient.SendMessage(
                    chatId: chatId,
                    text: $"✅ Рецепт '{selectedRecipe.Title}' добавлен в план питания на {date:dd.MM.yyyy} ({mealType})!");
            }
            else
            {
                await _botClient.SendMessage(chatId, "❌ Не удалось добавить рецепт в план питания.");
            }

            await _userService.RemoveUserTempData(chatId, "found_recipes_plan");
            await _userService.RemoveUserTempData(chatId, "selected_date");
            await _userService.RemoveUserTempData(chatId, "selected_meal_type");
            await _userService.UpdateUserState(chatId, "main");
            await SendMainMenu(chatId, user);
        }

        private async Task HandleViewMealPlanCommand(long chatId)
        {
            try
            {
                var user = await _userService.GetUser(chatId);
                if (user == null)
                {
                    await _botClient.SendMessage(chatId, "❌ Сначала запустите бота командой /start");
                    return;
                }

                await _userService.UpdateUserState(chatId, "waiting_view_plan_date");

                await _botClient.SendMessage(
                    chatId: chatId,
                    text: "📅 Выберите дату для просмотра плана питания:",
                    replyMarkup: KeyboardHelper.GetDateSelectionKeyboard());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при просмотре плана питания для {ChatId}", chatId);
                await _botClient.SendMessage(chatId, "❌ Ошибка при просмотре плана питания");
            }
        }

        private async Task HandleViewPlanDateInput(long chatId, string text)
        {
            if (text == "◀️ Назад")
            {
                await _botClient.SendMessage(
                    chatId: chatId,
                    text: "Возврат в главное меню",
                    replyMarkup: new ReplyKeyboardRemove());
                await _userService.UpdateUserState(chatId, "main");
                await SendMainMenu(chatId, await _userService.GetUser(chatId));
                return;
            }

            if (DateTime.TryParseExact(text, "dd.MM.yyyy", null, System.Globalization.DateTimeStyles.None, out var date))
            {
                await _botClient.SendMessage(
                    chatId: chatId,
                    text: $"📅 Загружаю план питания на {text}...",
                    replyMarkup: new ReplyKeyboardRemove());
                await ShowMealPlanForDate(chatId, DateOnly.FromDateTime(date));
            }
            else
            {
                await _botClient.SendMessage(chatId, "❌ Неверный формат даты. Используйте формат ДД.ММ.ГГГГ:");
            }
        }
        private async Task ShowMealPlanForDate(long chatId, DateOnly date)
        {
            try
            {
                var user = await _userService.GetUser(chatId);
                if (user == null) return;

                var mealPlan = await _mealPlanService.GetUserMealPlan(user.Id, date);
                foreach (var planItem in mealPlan)
                {
                    planItem.Recipe = await _recipeService.GetRecipeById(planItem.RecipeId);
                }

                var message = MessageHelper.GetMealPlanMessage(mealPlan, date);

                if (mealPlan.Count == 0)
                {
                    await _botClient.SendMessage(
                        chatId: chatId,
                        text: message,
                        replyMarkup: KeyboardHelper.GetBackToMainKeyboard());
                }
                else
                {
                    await _botClient.SendMessage(
                        chatId: chatId,
                        text: message,
                        replyMarkup: KeyboardHelper.GetMealPlanActionsKeyboard(mealPlan));
                }

                await _userService.UpdateUserState(chatId, "main");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка показа плана питания для {ChatId}", chatId);
                await _botClient.SendMessage(chatId, "❌ Ошибка при загрузке плана питания");
            }
        }

        private string FormatRecipeDetails(Recipe recipe)
        {
            var message = $"<b>{MessageHelper.EscapeHtml(recipe.Title)}</b>\n\n";

            if (!string.IsNullOrEmpty(recipe.Description))
            {
                message += $"<b>Описание:</b> {MessageHelper.EscapeHtml(recipe.Description)}\n\n";
            }

            message += $"<b>Категория:</b> {MessageHelper.EscapeHtml(GetCategoryDisplayName(recipe.Category))}\n";
            message += $"<b>Время приготовления:</b> {recipe.PreparationTime} мин\n";
            message += $"<b>Дата создания:</b> {recipe.CreatedDate:dd.MM.yyyy}\n";

            if (recipe.UserId.HasValue)
            {
                message += "<b>Автор:</b> личный рецепт\n";
            }
            else
            {
                message += "<b>Автор:</b> общий рецепт\n";
            }

            message += $"\n<b>Ингредиенты:</b>\n{MessageHelper.EscapeHtml(recipe.Ingredients)}\n";
            message += $"\n<b>Инструкции:</b>\n{MessageHelper.EscapeHtml(recipe.Instructions)}\n";
            message = message
                .Replace("<b>", "🍳 <b>")
                .Replace("<b>Описание:", "📝 <b>Описание:")
                .Replace("<b>Категория:", "🏷️ <b>Категория:")
                .Replace("<b>Время приготовления:", "⏰ <b>Время приготовления:")
                .Replace("<b>Дата создания:", "📅 <b>Дата создания:")
                .Replace("<b>Автор:", "👤 <b>Автор:")
                .Replace("<b>Ингредиенты:", "🛒 <b>Ингредиенты:")
                .Replace("<b>Инструкции:", "👩‍🍳 <b>Инструкции:");

            return message;
        }

        private string GetCategoryDisplayName(string category)
        {
            return category switch
            {
                "breakfast" => "Завтрак",
                "lunch" => "Обед",
                "dinner" => "Ужин",
                "snack" => "Перекус",
                _ => category
            };
        }
        private async Task HandleAddCustomIngredient(long chatId)
        {
            await _userService.UpdateUserState(chatId, "waiting_custom_ingredient");

            await _botClient.SendMessage(
                chatId: chatId,
                text: "🛒 Введите название ингредиента:",
                replyMarkup: KeyboardHelper.GetBackKeyboard());
        }

        private async Task HandleCustomIngredientInput(long chatId, string text)
        {
            if (text == "◀️ Назад")
            {
                await _userService.UpdateUserState(chatId, "main");
                await SendMainMenu(chatId, await _userService.GetUser(chatId));
                return;
            }

            var user = await _userService.GetUser(chatId);
            if (user == null) return;

            await _userService.SetUserTempData(chatId, "custom_ingredient", text);
            await _userService.UpdateUserState(chatId, "waiting_ingredient_quantity");
            await _botClient.SendMessage(
                chatId: chatId,
                text: $"📝 Введите количество для '{text}' (или нажмите 'Пропустить'):",
                replyMarkup: KeyboardHelper.GetQuantityKeyboard());
        }

        private async Task HandleIngredientQuantityInput(long chatId, string text)
        {
            if (text == "◀️ Назад")
            {
                await _userService.UpdateUserState(chatId, "waiting_custom_ingredient");
                await HandleAddCustomIngredient(chatId);
                return;
            }

            if (text == "Пропустить")
            {
                text = null;
            }

            var user = await _userService.GetUser(chatId);
            if (user == null) return;

            var ingredientName = await _userService.GetUserTempData(chatId, "custom_ingredient") as string;

            if (!string.IsNullOrEmpty(ingredientName))
            {
                var success = await _shoppingListService.AddCustomItem(user.Id, ingredientName, text);

                if (success)
                {
                    await _botClient.SendMessage(
                        chatId: chatId,
                        text: $"✅ Ингредиент '{MessageHelper.EscapeHtml(ingredientName)}' добавлен в список покупок!");
                }
                else
                {
                    await _botClient.SendMessage(chatId, "❌ Не удалось добавить ингредиент");
                }
            }

            await _userService.RemoveUserTempData(chatId, "custom_ingredient");
            await _userService.UpdateUserState(chatId, "main");
            await SendMainMenu(chatId, user);
        }
        private async Task HandleShoppingListManagement(long chatId)
        {
            await _userService.UpdateUserState(chatId, "shopping_management");

            await _botClient.SendMessage(
                chatId: chatId,
                text: "🛒 Управление списком покупок:",
                replyMarkup: KeyboardHelper.GetShoppingListManagementKeyboard());
        }
        private async Task HandleAddFromRecipe(long chatId)
        {
            await _userService.UpdateUserState(chatId, "waiting_recipe_search_shopping");

            await _botClient.SendMessage(
                chatId: chatId,
                text: "🔍 Введите название рецепта для добавления в список покупок:",
                replyMarkup: KeyboardHelper.GetBackKeyboard());
        }
        private async Task HandleViewShoppingList(long chatId)
        {
            try
            {
                var user = await _userService.GetUser(chatId);
                if (user == null)
                {
                    await _botClient.SendMessage(chatId, "❌ Сначала запустите бота командой /start");
                    return;
                }

                var shoppingList = await _shoppingListService.GetUserShoppingList(user.Id);
                var formattedList = await _shoppingListService.FormatShoppingList(shoppingList);
                var inlineKeyboard = KeyboardHelper.GetShoppingListInlineKeyboard(shoppingList);

                await _botClient.SendMessage(
                    chatId: chatId,
                    text: formattedList,
                    replyMarkup: inlineKeyboard,
                    parseMode: ParseMode.Markdown);

                await _userService.UpdateUserState(chatId, "main");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при показе списка покупок для {ChatId}", chatId);
                await _botClient.SendMessage(chatId, "❌ Ошибка при загрузке списка покупок");
            }
        }
        private async Task HandleRecipeSearchForShopping(long chatId, string text)
        {
            if (text == "◀️ Назад")
            {
                await _userService.UpdateUserState(chatId, "main");
                await HandleShoppingListManagement(chatId);
                return;
            }

            var recipes = await _recipeService.SearchRecipes(text);

            if (recipes == null || recipes.Count == 0)
            {
                await _botClient.SendMessage(chatId, "🔍 Рецепты не найдены. Попробуйте другой запрос:");
                return;
            }

            var displayedRecipes = recipes.Take(5).ToList();

            var message = "🍳 Найденные рецепты:\n\n";
            for (int i = 0; i < displayedRecipes.Count; i++)
            {
                message += $"{i + 1}. {displayedRecipes[i].Title}\n";
            }

            await _botClient.SendMessage(chatId, message);
            await _userService.SetUserTempData(chatId, "found_recipes_shopping", displayedRecipes);
            await _botClient.SendMessage(
                chatId: chatId,
                text: "📝 Введите номер рецепта для добавления в список покупок:",
                replyMarkup: KeyboardHelper.GetBackKeyboard());

            await _userService.UpdateUserState(chatId, "waiting_recipe_selection_shopping");
        }
        private async Task HandleRecipeSelectionForShopping(long chatId, string text)
        {
            if (text == "◀️ Назад")
            {
                await _userService.UpdateUserState(chatId, "waiting_recipe_search_shopping");
                await HandleAddFromRecipe(chatId);
                return;
            }

            if (!int.TryParse(text, out int recipeNumber) || recipeNumber < 1)
            {
                await _botClient.SendMessage(chatId, "❌ Введите корректный номер рецепта:");
                return;
            }

            var recipes = await _userService.GetUserTempData(chatId, "found_recipes_shopping") as List<Recipe>;
            var user = await _userService.GetUser(chatId);

            if (recipes == null || user == null || recipeNumber > recipes.Count)
            {
                await _botClient.SendMessage(chatId, "❌ Ошибка данных. Начните заново.");
                await _userService.UpdateUserState(chatId, "main");
                return;
            }

            var selectedRecipe = recipes[recipeNumber - 1];
            var success = await _shoppingListService.AddRecipeIngredients(user.Id, selectedRecipe.Id);

            if (success)
            {
                await _botClient.SendMessage(
                    chatId: chatId,
                    text: $"✅ Ингредиенты рецепта '{selectedRecipe.Title}' добавлены в список покупок!");
            }
            else
            {
                await _botClient.SendMessage(chatId, "❌ Не удалось добавить ингредиенты");
            }

            await _userService.UpdateUserState(chatId, "main");
            await SendMainMenu(chatId, user);
        }

        private async Task HandleShoppingManagementState(long chatId, string text, User user)
        {
            switch (text)
            {
                case "📋 Посмотреть список":
                    await HandleViewShoppingList(chatId);
                    break;
                case "➕ Добавить вручную":
                    await HandleAddCustomIngredient(chatId);
                    break;
                case "🍳 Добавить из рецепта":
                    await HandleAddFromRecipe(chatId);
                    break;
                case "🧹 Очистить весь список":
                    await HandleClearAllShoppingListCommand(chatId);
                    break;
                case "◀️ В меню":
                    await HandleCancelCommand(chatId);
                    break;
                default:
                    await _botClient.SendMessage(chatId, "Выберите действие из меню:");
                    break;
            }
        }
        private async Task HandleClearAllShoppingListCommand(long chatId)
        {
            try
            {
                var user = await _userService.GetUser(chatId);
                if (user == null)
                {
                    await _botClient.SendMessage(chatId, "❌ Сначала запустите бота командой /start");
                    return;
                }

                var shoppingList = await _shoppingListService.GetUserShoppingList(user.Id);
                if (shoppingList.Count == 0)
                {
                    await _botClient.SendMessage(
                        chatId: chatId,
                        text: "🛒 Список покупок и так пуст!",
                        replyMarkup: KeyboardHelper.GetShoppingListManagementKeyboard());
                    return;
                }

                await _botClient.SendMessage(
                    chatId: chatId,
                    text: "⚠️ Вы уверены, что хотите очистить ВЕСЬ список покупок?\n\n" +
                          $"📊 *Всего товаров:* {shoppingList.Count}\n" +
                          "❌ Это действие нельзя отменить!",
                    replyMarkup: KeyboardHelper.GetConfirmationKeyboard("clear_all_shopping", "all"),
                    parseMode: ParseMode.Markdown);
                await _userService.UpdateUserState(chatId, "shopping_management");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при очистке списка покупок для {ChatId}", chatId);
                await _botClient.SendMessage(
                    chatId: chatId,
                    text: "❌ Ошибка при очистке списка",
                    replyMarkup: KeyboardHelper.GetShoppingListManagementKeyboard());
            }
        }
    }
}