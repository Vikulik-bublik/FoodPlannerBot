using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using FoodPlannerBot.Core.Entities;
using FoodPlannerBot.Core.Entities.FoodPlannerBot.Core.Entities;
using FoodPlannerBot.Helpers;
using FoodPlannerBot.Services;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;

namespace FoodPlannerBot.Handlers
{
    public class CallbackQueryHandler
    {
        private readonly ITelegramBotClient _botClient;
        private readonly UserService _userService;
        private readonly ShoppingListService _shoppingListService;
        private readonly MealPlanService _mealPlanService;
        private readonly ILogger<CallbackQueryHandler> _logger;

        public CallbackQueryHandler(ITelegramBotClient botClient, 
            UserService userService,
            ShoppingListService shoppingListService,
            MealPlanService mealPlanService,
            ILogger<CallbackQueryHandler> logger = null)
        {
            _botClient = botClient;
            _userService = userService;
            _shoppingListService = shoppingListService;
            _mealPlanService = mealPlanService;
            _logger = logger;
        }

        public async Task HandleCallbackQueryAsync(CallbackQuery callbackQuery)
        {
            if (callbackQuery?.Message == null)
            {
                _logger?.LogWarning("Получен нулевой Коллбэк или сообщение");
                return;
            }

            var chatId = callbackQuery.Message.Chat.Id;
            var data = callbackQuery.Data;

            try
            {
                if (data == "edit_meals_list")
                {
                    await ShowEditMealsList(chatId);
                }
                else if (data == "back_to_meals_list")
                {
                    await ShowMealTimes(chatId);
                }
                else if (data == "back_to_edit_list")
                {
                    await ShowEditMealsList(chatId);
                }
                if (data.StartsWith("edit_meal_"))
                {
                    if (int.TryParse(data.Split('_')[2], out int mealIndex))
                        await EditMeal(chatId, mealIndex);
                }
                else if (data.StartsWith("delete_meal_"))
                {
                    if (int.TryParse(data.Split('_')[2], out int mealIndex))
                        await DeleteMeal(chatId, mealIndex);
                }
                else if (data.StartsWith("edit_time_"))
                {
                    if (int.TryParse(data.Split('_')[2], out int mealIndex))
                        await HandleEditTimeRequest(chatId, mealIndex);
                }
                else if (data.StartsWith("edit_name_"))
                {
                    if (int.TryParse(data.Split('_')[2], out int mealIndex))
                        await HandleEditNameRequest(chatId, mealIndex);
                }
                else if (data.StartsWith("toggle_meal_"))
                {
                    if (int.TryParse(data.Split('_')[2], out int mealIndex))
                        await ToggleMeal(chatId, mealIndex);
                }
                else if (data == "enable_all")
                {
                    await EnableAllReminders(chatId);
                }
                else if (data == "disable_all")
                {
                    await DisableAllReminders(chatId);
                }
                else if (data == "back_to_main")
                {
                    await SendMainMenu(chatId);
                }
                else if (data == "reset_confirm_all")
                {
                    await HandleResetConfirmation(chatId);
                }
                else if (data == "reset_cancel_all")
                {
                    await _botClient.SendMessage(chatId, "❌ Сброс отменен.");
                    await SendMainMenu(chatId);
                }
                else if (data == "set_reminder_time")
                {
                    await HandleSetReminderTime(chatId);
                }
                else if (data.StartsWith("edit_reminder_"))
                {
                    if (int.TryParse(data.Split('_')[2], out int mealIndex))
                        await HandleEditReminderRequest(chatId, mealIndex);
                }
                else if (data.StartsWith("set_reminder_"))
                {
                    var parts = data.Split('_');
                    if (parts.Length >= 3 && int.TryParse(parts[2], out int minutes) &&
                        int.TryParse(parts[3], out int mealIndex))
                    {
                        await SetReminderTime(chatId, mealIndex, minutes);
                    }
                }
                else if (data.StartsWith("add_to_shopping_"))
                {
                    if (int.TryParse(data.Split('_')[3], out int recipeIndex))
                        await HandleAddRecipeToShoppingList(chatId, recipeIndex);
                }
                else if (data.StartsWith("toggle_purchased_"))
                {
                    var parts = data.Split('_');
                    if (parts.Length >= 3 && int.TryParse(parts[2], out int itemId))
                    {
                        await HandleTogglePurchasedStatus(chatId, itemId, callbackQuery);
                    }
                }
                else if (data == "refresh_shopping_list")
                {
                    await HandleRefreshShoppingList(chatId, callbackQuery);
                }
                else if (data == "clear_purchased")
                {
                    await HandleClearPurchasedItems(chatId, callbackQuery);
                }
                else if (data == "clear_all_shopping_confirm_all")
                {
                    await HandleClearAllShoppingListConfirm(chatId, callbackQuery);
                }
                else if (data == "clear_all_shopping_cancel_all")
                {
                    await _botClient.AnswerCallbackQuery(callbackQuery.Id, "❌ Очистка отменена");
                    await _userService.UpdateUserState(chatId, "shopping_management");
                    await _botClient.SendMessage(
                        chatId: chatId,
                        text: "Очистка списка отменена",
                        replyMarkup: KeyboardHelper.GetShoppingListManagementKeyboard());
                }
                else if (data == "ignore_category" || data == "ignore_space")
                {
                    await _botClient.AnswerCallbackQuery(callbackQuery.Id);
                    return;
                }
                else if (data.StartsWith("delete_plan_"))
                {
                    if (int.TryParse(data.Split('_')[2], out int mealPlanId))
                    {
                        await HandleDeletePlanRequest(chatId, mealPlanId, callbackQuery.Message.MessageId);
                    }
                }
                else if (data.StartsWith("confirm_delete_plan_"))
                {
                    if (int.TryParse(data.Split('_')[3], out int mealPlanId))
                    {
                        await HandleConfirmDeletePlan(chatId, mealPlanId, callbackQuery.Message.MessageId);
                    }
                }
                else if (data.StartsWith("cancel_delete_plan_"))
                {
                    await _botClient.DeleteMessage(chatId, callbackQuery.Message.MessageId);
                    await SendMainMenu(chatId);
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка Коллбэка: {Data}", data);
                await _botClient.SendMessage(chatId, "❌ Произошла ошибка при обработке запроса");
            }
            finally
            {
                await _botClient.AnswerCallbackQuery(callbackQuery.Id);
            }
        }

        private async Task ShowMealTimes(long chatId)
        {
            var mealTimes = await _userService.GetUserMealTimes(chatId);

            await _botClient.SendMessage(
                chatId: chatId,
                text: MessageHelper.GetMealTimesMessage(mealTimes),
                replyMarkup: KeyboardHelper.GetMealTimesKeyboard(mealTimes));
        }

        private async Task ShowEditMealsList(long chatId)
        {
            var mealTimes = await _userService.GetUserMealTimes(chatId);

            await _botClient.SendMessage(
                chatId: chatId,
                text: MessageHelper.GetEditMealsMessage(mealTimes),
                replyMarkup: KeyboardHelper.GetEditMealsKeyboard(mealTimes));
        }

        private async Task EditMeal(long chatId, int mealIndex)
        {
            var mealTimes = await _userService.GetUserMealTimes(chatId);
            if (mealIndex < 0 || mealIndex >= mealTimes.Count)
            {
                await _botClient.SendMessage(chatId, "❌ Прием пищи не найден");
                return;
            }

            var meal = mealTimes[mealIndex];

            await _botClient.SendMessage(
                chatId: chatId,
                text: MessageHelper.GetSingleMealDetailsMessage(meal),
                replyMarkup: KeyboardHelper.GetEditSingleMealKeyboard(mealIndex));
        }

        private async Task DeleteMeal(long chatId, int mealIndex)
        {
            var mealTimes = await _userService.GetUserMealTimes(chatId);
            if (mealIndex < 0 || mealIndex >= mealTimes.Count)
            {
                await _botClient.SendMessage(chatId, "❌ Прием пищи не найден");
                return;
            }

            var mealName = mealTimes[mealIndex].Name;

            if (await _userService.RemoveMealTime(chatId, mealIndex))
            {
                await _botClient.SendMessage(
                    chatId: chatId,
                    text: MessageHelper.GetMealDeletedMessage(mealName));
            }
            else
            {
                await _botClient.SendMessage(
                    chatId: chatId,
                    text: "❌ Не удалось удалить прием пищи");
            }

            await ShowMealTimes(chatId);
        }

        private async Task HandleEditTimeRequest(long chatId, int mealIndex)
        {
            var mealTimes = await _userService.GetUserMealTimes(chatId);
            if (mealIndex < 0 || mealIndex >= mealTimes.Count)
            {
                await _botClient.SendMessage(chatId, "❌ Прием пищи не найден");
                _userService.ForceRefreshCache(chatId);
                return;
            }

            await _userService.SetUserTempData(chatId, "editing_meal_index", mealIndex);
            await _userService.UpdateUserState(chatId, "waiting_edit_time");

            var meal = mealTimes[mealIndex];

            await _botClient.SendMessage(
                chatId: chatId,
                text: $"✏️ Редактирование времени для '{MessageHelper.EscapeHtml(meal.Name)}'\n" +
                      $"Текущее время: {meal.Time:hh\\:mm}\n\n" +
                      "Введите новое время в формате ЧЧ:MM (например, 09:30):",
                replyMarkup: KeyboardHelper.GetBackKeyboard());
        }

        private async Task HandleEditNameRequest(long chatId, int mealIndex)
        {
            var mealTimes = await _userService.GetUserMealTimes(chatId);
            if (mealIndex < 0 || mealIndex >= mealTimes.Count)
            {
                await _botClient.SendMessage(chatId, "❌ Прием пищи не найден");
                _userService.ForceRefreshCache(chatId);
                return;
            }

            await _userService.SetUserTempData(chatId, "editing_meal_index", mealIndex);
            await _userService.UpdateUserState(chatId, "waiting_edit_name");

            var meal = mealTimes[mealIndex];

            await _botClient.SendMessage(
                chatId: chatId,
                text: $"✏️ Редактирование названия для приема пищи в {meal.Time:hh\\:mm}\n" +
                      $"📝 Текущее название: '{MessageHelper.EscapeHtml(meal.Name)}'\n\n" +
                      "Введите новое название (максимум 50 символов):",
                replyMarkup: KeyboardHelper.GetBackKeyboard(), parseMode: ParseMode.Html);
        }

        private async Task ToggleMeal(long chatId, int mealIndex)
        {
            if (await _userService.ToggleMealTime(chatId, mealIndex))
            {
                var mealTimes = await _userService.GetUserMealTimes(chatId);
                var meal = mealTimes[mealIndex];

                await _botClient.SendMessage(
                    chatId: chatId,
                    text: $"{(meal.IsActive ? "✅ Включены" : "❌ Выключены")} напоминания для {MessageHelper.EscapeHtml(meal.Name)}");
            }
            else
            {
                await _botClient.SendMessage(
                    chatId: chatId,
                    text: "❌ Не удалось изменить статус напоминаний");
            }

            await ShowMealTimes(chatId);
        }

        private async Task EnableAllReminders(long chatId)
        {
            try
            {
                var mealTimes = await _userService.GetUserMealTimes(chatId);

                foreach (var mealTime in mealTimes)
                {
                    mealTime.IsActive = true;
                    await _userService.UpdateMealTime(chatId,
                        mealTimes.IndexOf(mealTime),
                        mealTime.Name,
                        mealTime.Time);
                }

                await _botClient.SendMessage(
                    chatId: chatId,
                    text: "✅ Все напоминания включены!",
                    replyMarkup: new ReplyKeyboardRemove());

                var user = await _userService.GetUser(chatId);
                if (user != null)
                {
                    await SendMainMenu(chatId);
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка включения всех напоминаний для чата {ChatId}", chatId);
                await _botClient.SendMessage(chatId, "❌ Не удалось включить все напоминания");
            }
        }

        private async Task DisableAllReminders(long chatId)
        {
            try
            {
                var mealTimes = await _userService.GetUserMealTimes(chatId);

                foreach (var mealTime in mealTimes)
                {
                    mealTime.IsActive = false;
                    await _userService.UpdateMealTime(chatId,
                        mealTimes.IndexOf(mealTime),
                        mealTime.Name,
                        mealTime.Time);
                }

                await _botClient.SendMessage(
                    chatId: chatId,
                    text: "❌ Все напоминания выключены!",
                    replyMarkup: new ReplyKeyboardRemove());

                var user = await _userService.GetUser(chatId);
                if (user != null)
                {
                    await SendMainMenu(chatId);
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при отключении всех напоминаний для чата {ChatId}", chatId);
                await _botClient.SendMessage(chatId, "❌ Не удалось выключить все напоминания");
            }
        }
       
        private async Task SendMainMenu(long chatId)
        {
            var user = await _userService.GetUser(chatId);
            if (user == null) return;

            var hasConfiguredMeals = await _userService.HasUserConfiguredMeals(chatId);
            var safeFirstName = MessageHelper.EscapeHtml(user.FirstName);
            await _botClient.SendMessage(
                chatId: chatId,
                text: $"Главное меню, {safeFirstName}!",
                replyMarkup: KeyboardHelper.GetMainMenuKeyboard(hasConfiguredMeals), parseMode: ParseMode.Html);
        }

        private async Task HandleResetConfirmation(long chatId)
        {
            try
            {
                var firstName = await _userService.GetUserTempData(chatId, "reset_user_firstname") as string;
                var success = await _userService.ClearAllUserMealTimes(chatId);

                if (success)
                {
                    await _userService.RemoveUserTempData(chatId, "reset_user_firstname");

                    await _botClient.SendMessage(
                        chatId: chatId,
                        text: $"✅ Все настройки сброшены, {MessageHelper.EscapeHtml(firstName)}! Вы можете начать заново.",
                        replyMarkup: KeyboardHelper.GetMainMenuKeyboard(false), parseMode: ParseMode.Html);
                }
                else
                {
                    await _botClient.SendMessage(chatId, "❌ Не удалось сбросить настройки.");
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка сброса настроек чата {ChatId}", chatId);
                await _botClient.SendMessage(chatId, "❌ Произошла ошибка при сбросе настроек.");
            }
        }

        private async Task HandleSetReminderTime(long chatId)
        {
            await _userService.UpdateUserState(chatId, "waiting_reminder_time_all");

            await _botClient.SendMessage(
                chatId: chatId,
                text: "⏰ Установите время напоминания для всех приемов пищи:\n\n" +
                      "• Используйте кнопки для быстрого выбора\n" +
                      "• Или введите любое число от 0 до 120\n\n" +
                      "0 - напоминать в момент события\n" +
                      "15 - за 15 минут\n" +
                      "30 - за 30 минут\n" +
                      "60 - за 1 час",
                replyMarkup: KeyboardHelper.GetReminderTimeKeyboard());
        }
        private async Task HandleEditReminderRequest(long chatId, int mealIndex)
        {
            var mealTimes = await _userService.GetUserMealTimes(chatId);
            if (mealIndex < 0 || mealIndex >= mealTimes.Count)
            {
                await _botClient.SendMessage(chatId, "❌ Прием пищи не найден");
                return;
            }

            var meal = mealTimes[mealIndex];
            await _userService.SetUserTempData(chatId, "editing_reminder_meal_index", mealIndex);
            await _userService.SetUserTempData(chatId, "editing_meal_index", mealIndex);
            await _userService.UpdateUserState(chatId, "waiting_reminder_time");


            await _botClient.SendMessage(
                chatId: chatId,
                text: $"⏰ Настройка напоминания для '{MessageHelper.EscapeHtml(meal.Name)}'\n" +
                      $"Текущая настройка: {(meal.ReminderMinutes > 0 ? $"за {meal.ReminderMinutes} минут" : "в момент времени")}\n\n" +
                      "Выберите время напоминания:",
                replyMarkup: KeyboardHelper.GetReminderSettingsKeyboard(mealIndex));
        }
        private async Task SetReminderTime(long chatId, int mealIndex, int minutes)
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
                if (mealIndex < 0 || mealIndex >= mealTimes.Count)
                {
                    await _botClient.SendMessage(chatId, "❌ Прием пищи не найден");
                    return;
                }

                var meal = mealTimes[mealIndex];
                var remindAtTime = minutes == 0;

                if (await _userService.UpdateMealTimeReminderSettings(chatId, mealIndex, minutes, remindAtTime))
                {
                    await _userService.UpdateUserState(chatId, "main");
                    await _userService.RemoveUserTempData(chatId, "editing_reminder_meal_index");
                    await _userService.RemoveUserTempData(chatId, "editing_meal_index");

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
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка установки напоминания для чата {ChatId}", chatId);
                await _botClient.SendMessage(chatId, "❌ Произошла ошибка при установке напоминания");
            }
        }
        private async Task HandleAddRecipeToShoppingList(long chatId, int recipeIndex)
        {
            var recipes = await _userService.GetUserTempData(chatId, "found_recipes") as List<Recipe>;
            var user = await _userService.GetUser(chatId);

            if (recipes == null || user == null || recipeIndex < 0 || recipeIndex >= recipes.Count)
            {
                await _botClient.SendMessage(chatId, "❌ Ошибка при добавлении рецепта");
                return;
            }

            var recipe = recipes[recipeIndex];
            var success = await _shoppingListService.AddRecipeIngredients(user.Id, recipe.Id);

            if (success)
            {
                await _botClient.SendMessage(
                    chatId: chatId,
                    text: $"✅ Ингредиенты рецепта '{MessageHelper.EscapeHtml(recipe.Title)}' добавлены в список покупок!");
            }
            else
            {
                await _botClient.SendMessage(chatId, "❌ Не удалось добавить ингредиенты");
            }
        }

        private async Task HandleClearPurchasedItems(long chatId, CallbackQuery callbackQuery)
        {
            try
            {
                var user = await _userService.GetUser(chatId);
                if (user == null)
                {
                    await _botClient.AnswerCallbackQuery(callbackQuery.Id, "❌ Пользователь не найден");
                    return;
                }
                var shoppingList = await _shoppingListService.GetUserShoppingList(user.Id);
                var purchasedItems = shoppingList.Count(i => i.IsPurchased);

                if (purchasedItems == 0)
                {
                    await _botClient.AnswerCallbackQuery(callbackQuery.Id, "ℹ️ Нет купленных товаров для очистки");
                    return;
                }
                var success = await _shoppingListService.ClearPurchasedItems(user.Id);

                if (success)
                {
                    shoppingList = await _shoppingListService.GetUserShoppingList(user.Id);

                    if (shoppingList.Count == 0)
                    {
                        await _botClient.DeleteMessage(chatId, callbackQuery.Message.MessageId);
                        await _botClient.SendMessage(
                            chatId: chatId,
                            text: "✅ Купленные товары очищены! 🛒 Список покупок пуст.",
                            replyMarkup: KeyboardHelper.GetShoppingListManagementKeyboard());
                    }
                    else
                    {
                        var formattedList = await _shoppingListService.FormatShoppingList(shoppingList);
                        var inlineKeyboard = KeyboardHelper.GetShoppingListInlineKeyboard(shoppingList);

                        await _botClient.EditMessageText(
                            chatId: chatId,
                            messageId: callbackQuery.Message.MessageId,
                            text: formattedList + $"\n\n`✅ Удалено {purchasedItems} товаров`",
                            replyMarkup: inlineKeyboard,
                            parseMode: ParseMode.Markdown);
                    }

                    await _botClient.AnswerCallbackQuery(callbackQuery.Id, $"✅ Удалено {purchasedItems} товаров");
                }
                else
                {
                    await _botClient.AnswerCallbackQuery(callbackQuery.Id, "❌ Не удалось очистить купленные товары");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка очистки купленных товаров для {ChatId}", chatId);
                await _botClient.AnswerCallbackQuery(callbackQuery.Id, "❌ Ошибка при очистке");
            }
        }

        private async Task HandleTogglePurchasedStatus(long chatId, int itemId, CallbackQuery callbackQuery)
        {
            try
            {
                var user = await _userService.GetUser(chatId);
                if (user == null)
                {
                    await _botClient.AnswerCallbackQuery(callbackQuery.Id, "❌ Пользователь не найден");
                    return;
                }
                var success = await _shoppingListService.TogglePurchasedStatus(itemId, user.Id);
                if (success)
                {
                    var shoppingList = await _shoppingListService.GetUserShoppingList(user.Id);
                    var formattedList = await _shoppingListService.FormatShoppingList(shoppingList);
                    try
                    {
                        await _botClient.DeleteMessage(chatId, callbackQuery.Message.MessageId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Не удалось удалить сообщение {MessageId}", callbackQuery.Message.MessageId);
                    }
                    await _botClient.SendMessage(
                        chatId: chatId,
                        text: formattedList,
                        replyMarkup: KeyboardHelper.GetShoppingListActionsKeyboard(),
                        parseMode: ParseMode.Markdown);

                    await _botClient.AnswerCallbackQuery(callbackQuery.Id, "✅ Статус обновлен");
                }
                else
                {
                    await _botClient.AnswerCallbackQuery(callbackQuery.Id, "❌ Не удалось обновить статус");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка переключения статуса для {ChatId}, itemId: {ItemId}", chatId, itemId);
                await _botClient.AnswerCallbackQuery(callbackQuery.Id, "❌ Ошибка при обновлении");
            }
        }

        private async Task HandleRefreshShoppingList(long chatId, CallbackQuery callbackQuery)
        {
            try
            {
                var user = await _userService.GetUser(chatId);
                if (user == null)
                {
                    await _botClient.AnswerCallbackQuery(callbackQuery.Id, "❌ Пользователь не найден");
                    return;
                }

                var shoppingList = await _shoppingListService.GetUserShoppingList(user.Id);
                var formattedList = await _shoppingListService.FormatShoppingList(shoppingList);
                var inlineKeyboard = KeyboardHelper.GetShoppingListInlineKeyboard(shoppingList);
                formattedList += $"\n\n`🔄 Обновлено: {DateTime.Now:HH:mm:ss}`";

                if (callbackQuery.Message.Text == formattedList &&
                    callbackQuery.Message.ReplyMarkup != null)
                {
                    await _botClient.AnswerCallbackQuery(callbackQuery.Id, "✅ Список уже актуален");
                    return;
                }

                await _botClient.EditMessageText(
                    chatId: chatId,
                    messageId: callbackQuery.Message.MessageId,
                    text: formattedList,
                    replyMarkup: inlineKeyboard,
                    parseMode: ParseMode.Markdown);

                await _botClient.AnswerCallbackQuery(callbackQuery.Id, "✅ Список обновлен");
                await _userService.UpdateUserState(chatId, "main");
            }
            catch (Telegram.Bot.Exceptions.ApiRequestException ex) when (ex.Message.Contains("message is not modified"))
            {
                await _botClient.AnswerCallbackQuery(callbackQuery.Id, "✅ Список уже актуален");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка обновления списка покупок для {ChatId}", chatId);
                await _botClient.AnswerCallbackQuery(callbackQuery.Id, "❌ Ошибка при обновлении");
            }
        }
        private async Task HandleClearAllShoppingListConfirm(long chatId, CallbackQuery callbackQuery)
        {
            try
            {
                var user = await _userService.GetUser(chatId);
                if (user == null)
                {
                    await _botClient.AnswerCallbackQuery(callbackQuery.Id, "❌ Пользователь не найден");
                    return;
                }

                var success = await _shoppingListService.ClearAllItems(user.Id);

                if (success)
                {
                    await _botClient.AnswerCallbackQuery(callbackQuery.Id, "✅ Весь список очищен");

                    if (callbackQuery.Message != null)
                    {
                        await _botClient.DeleteMessage(chatId, callbackQuery.Message.MessageId);
                    }

                    await _botClient.SendMessage(
                        chatId: chatId,
                        text: "✅ *Весь список покупок очищен!*",
                        parseMode: ParseMode.Markdown,
                        replyMarkup: KeyboardHelper.GetShoppingListManagementKeyboard());
                    await _userService.UpdateUserState(chatId, "shopping_management");
                }
                else
                {
                    await _botClient.AnswerCallbackQuery(callbackQuery.Id, "❌ Не удалось очистить список");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка очистки всего списка покупок для {ChatId}", chatId);
                await _botClient.AnswerCallbackQuery(callbackQuery.Id, "❌ Ошибка при очистке");
            }

        }
        private async Task HandleDeletePlanRequest(long chatId, int mealPlanId, int messageId)
        {
            await _botClient.EditMessageText(
                chatId: chatId,
                messageId: messageId,
                text: MessageHelper.GetDeletePlanConfirmationMessage(),
                replyMarkup: KeyboardHelper.GetDeletePlanConfirmationKeyboard(mealPlanId));
        }

        private async Task HandleConfirmDeletePlan(long chatId, int mealPlanId, int messageId)
        {
            var success = await _mealPlanService.RemoveFromMealPlan(mealPlanId);

            if (success)
            {
                await _botClient.EditMessageText(
                    chatId: chatId,
                    messageId: messageId,
                    text: MessageHelper.GetPlanDeletedMessage());
            }
            else
            {
                await _botClient.EditMessageText(
                    chatId: chatId,
                    messageId: messageId,
                    text: MessageHelper.GetPlanDeleteFailedMessage());
            }
    
            await Task.Delay(2000);
            await _botClient.DeleteMessage(chatId, messageId);
            await SendMainMenu(chatId);
        }
    }
}
