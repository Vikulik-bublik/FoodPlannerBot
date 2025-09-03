using System;
using System.Threading;
using System.Threading.Tasks;
using FoodPlannerBot.Handlers;
using FoodPlannerBot.Services;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Microsoft.Extensions.Logging;

namespace FoodPlannerBot
{
    public class FoodPlannerBot : IDisposable
    {
        private readonly ITelegramBotClient _botClient;
        private readonly UserService _userService;
        private readonly MessageHandler _messageHandler;
        private readonly CallbackQueryHandler _callbackHandler;
        private readonly ReminderHandler _reminderHandler;
        private readonly ILogger<FoodPlannerBot> _logger;
        private readonly CancellationTokenSource _cts = new();
        private bool _disposed = false;

        public FoodPlannerBot(
            ITelegramBotClient botClient,
            UserService userService,
            MessageHandler messageHandler,
            CallbackQueryHandler callbackHandler,
            ReminderHandler reminderHandler,
            ILogger<FoodPlannerBot> logger)
        {
            _botClient = botClient;
            _userService = userService;
            _messageHandler = messageHandler;
            _callbackHandler = callbackHandler;
            _reminderHandler = reminderHandler;
            _logger = logger;

            InitializeBot();
        }

        private void InitializeBot()
        {
            try
            {
                var receiverOptions = new ReceiverOptions
                {
                    AllowedUpdates = new[] { UpdateType.Message, UpdateType.CallbackQuery }
                };

                _botClient.StartReceiving(
                    updateHandler: HandleUpdateAsync,
                    errorHandler: HandlePollingErrorAsync,
                    receiverOptions: receiverOptions,
                    cancellationToken: _cts.Token
                );

                _logger.LogInformation("Бот успешно инициализирован");
            }
            catch (Exception ex)
            {
                _logger.LogCritical(ex, "Ошибка при инициализации бота");
                throw;
            }
        }

        private async Task HandleUpdateAsync(ITelegramBotClient botClient, Update update, CancellationToken cancellationToken)
        {
            if (_disposed) return;

            try
            {
                if (update.Message != null)
                {
                    await _messageHandler.HandleMessageAsync(update.Message);
                }
                else if (update.CallbackQuery != null)
                {
                    await _callbackHandler.HandleCallbackQueryAsync(update.CallbackQuery);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка обработки обновления типа: {UpdateType}", update.Type);
            }
        }

        private Task HandlePollingErrorAsync(ITelegramBotClient botClient, Exception exception, CancellationToken cancellationToken)
        {
            _logger.LogError(exception, "Операция получения обновлений отменена");
            return Task.CompletedTask;
        }

        public void Dispose()
        {
            if (_disposed) return;

            _disposed = true;
            _logger.LogInformation("Завершение работы бота...");
            _cts.Cancel();
            _cts.Dispose();
            _reminderHandler?.Dispose();
            _logger.LogInformation("Ошибка при освобождении ресурсов бота");
        }
    }
}