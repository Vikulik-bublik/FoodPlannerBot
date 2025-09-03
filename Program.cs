using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FoodPlannerBot.Handlers;
using FoodPlannerBot.Infrastructure.DataAccess;
using FoodPlannerBot.Infrastructure.DataAccess.Repository;
using FoodPlannerBot.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace FoodPlannerBot
{
    class Program
    {
        static async Task Main(string[] args)
        {
            try
            {
                // Получаем строку подключения к БД и токен ботя из переменных окружения
                var connectionString = Environment.GetEnvironmentVariable("FoodPlaner_DB_CONNECTION_STRING", EnvironmentVariableTarget.User);
                Console.WriteLine("База данных подключена");
                if (string.IsNullOrEmpty(connectionString))
                {
                    Console.WriteLine("Ошибка: Строка подключения к БД не найдена в переменных окружения");
                    return;
                }

                string botToken = Environment.GetEnvironmentVariable("TELEGRAM_FoodplannerBOT_TOKEN", EnvironmentVariableTarget.User);
                Console.WriteLine("Токен бота найден");
                if (string.IsNullOrEmpty(botToken))
                {
                    Console.WriteLine("Ошибка: Токен бота не найден в переменных окружения");
                    return;
                }

                // Конфигурируемые параметры из переменных окружения для времени
                var userTimeZone = Environment.GetEnvironmentVariable("USER_TIMEZONE") ?? "Russian Standard Time";
                var reminderCheckInterval = int.TryParse(
                    Environment.GetEnvironmentVariable("REMINDER_CHECK_INTERVAL_MINUTES"), out var interval)
                    ? interval : 1;

                Console.WriteLine($"Настройки: TimeZone={userTimeZone}, CheckInterval={interval}min");

                // Настройка dependency injection
                var serviceProvider = new ServiceCollection()
                    .AddLogging(configure => configure
                        .AddConsole()
                        .SetMinimumLevel(LogLevel.Information))
                    .AddSingleton<IDataContextFactory<ToDoDataContext>>(new DataContextFactory(connectionString))
                    .AddScoped<IUserRepository, SqlUserRepository>()
                    .AddScoped<IMealTimeRepository, SqlMealTimeRepository>()
                    .AddScoped<IRecipeRepository, SqlRecipeRepository>()
                    .AddScoped<IMealPlanRepository, SqlMealPlanRepository>()
                    .AddScoped<IShoppingListRepository, SqlShoppingListRepository>()
                    .AddScoped<UserService>()
                    .AddScoped<RecipeService>()
                    .AddScoped<MealPlanService>()
                    .AddScoped<ShoppingListService>()
                    .AddScoped<MessageHandler>()
                    .AddScoped<CallbackQueryHandler>()
                    .AddSingleton<ReminderHandler>()
                    .AddSingleton<ITelegramBotClient>(new TelegramBotClient(botToken))
                    // Регистрация конфигурационных параметров
                    .AddSingleton(new ReminderConfig
                    {
                        UserTimeZone = userTimeZone,
                        CheckIntervalMinutes = reminderCheckInterval
                    })
                    .BuildServiceProvider();

                Console.WriteLine("Запуск бота FoodPlanner...");

                var bot = new FoodPlannerBot(
                    serviceProvider.GetRequiredService<ITelegramBotClient>(),
                    serviceProvider.GetRequiredService<UserService>(),
                    serviceProvider.GetRequiredService<MessageHandler>(),
                    serviceProvider.GetRequiredService<CallbackQueryHandler>(),
                    serviceProvider.GetRequiredService<ReminderHandler>(),
                    serviceProvider.GetRequiredService<ILogger<FoodPlannerBot>>()
                );

                // Устанавливаем меню команд
                await SetBotCommands(serviceProvider.GetRequiredService<ITelegramBotClient>());

                Console.WriteLine("Бот успешно запущен!");
                Console.WriteLine("Нажмите Ctrl+C для остановки...");

                var completionSource = new TaskCompletionSource<bool>();
                Console.CancelKeyPress += (s, e) =>
                {
                    e.Cancel = true;
                    completionSource.SetResult(true);
                };

                await completionSource.Task;

                Console.WriteLine("Завершение работы...");
                (serviceProvider as IDisposable)?.Dispose();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Критическая ошибка: {ex.Message}");
                Console.WriteLine($"StackTrace: {ex.StackTrace}");
            }
        }

        private static async Task SetBotCommands(ITelegramBotClient botClient)
        {
            try
            {
                var commands = new List<BotCommand>
                {
                    new() { Command = "start", Description = "Запуск бота и приветствие" },
                    new() { Command = "help", Description = "Справка по всем функциям" },
                    new() { Command = "info", Description = "Информация о ваших настройках" },
                    new() { Command = "meals", Description = "Ваши приемы пищи" },
                    new() { Command = "plan", Description = "Управление планом питания" },
                    new() { Command = "recipes", Description = "Поиск рецептов" },
                    new() { Command = "shopping", Description = "Список покупок" },
                    new() { Command = "reminders", Description = "Управление напоминаниями" },
                    new() { Command = "reset", Description = "Сброс настроек" },
                    new() { Command = "cancel", Description = "Отмена текущего действия" }
                };

                await botClient.SetMyCommands(
                    commands,
                    scope: new BotCommandScopeDefault(),
                    languageCode: "ru"
                );

                Console.WriteLine("Меню команд установлено!");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка установки команд: {ex.Message}");
            }
        }
    }

    // Класс для конфигурации ReminderHandler
    public class ReminderConfig
    {
        public string UserTimeZone { get; set; } = "Russian Standard Time";
        public int CheckIntervalMinutes { get; set; } = 1;
    }
}