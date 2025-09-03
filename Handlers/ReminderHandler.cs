using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Telegram.Bot;
using FoodPlannerBot.Services;
using FoodPlannerBot.Core.Entities;
using Microsoft.Extensions.Logging;

namespace FoodPlannerBot.Handlers
{
    public class ReminderHandler : IDisposable
    {
        private readonly ITelegramBotClient _botClient;
        private readonly UserService _userService;
        private readonly ILogger<ReminderHandler> _logger;
        private readonly TimeZoneInfo _userTimeZone;
        private readonly PeriodicTimer _periodicTimer;
        private readonly CancellationTokenSource _cts = new();
        private readonly SemaphoreSlim _checkLock = new(1, 1);
        private bool _disposed = false;
        private Task _timerTask;

        public ReminderHandler(ITelegramBotClient botClient, UserService userService, ILogger<ReminderHandler> logger, ReminderConfig config)
        {
            _botClient = botClient;
            _userService = userService;
            _logger = logger;

            try
            {
                _userTimeZone = TimeZoneInfo.FindSystemTimeZoneById(config.UserTimeZone);
            }
            catch (TimeZoneNotFoundException)
            {
                _logger.LogWarning("Временная зона {TimeZone} не найдена, использую UTC", config.UserTimeZone);
                _userTimeZone = TimeZoneInfo.Utc;
            }

            _periodicTimer = new PeriodicTimer(TimeSpan.FromMinutes(config.CheckIntervalMinutes));
            _timerTask = StartReminderTimerAsync();
            _logger.LogInformation("Обработчик напоминаний инициализирован. Временная зона: {TimeZone}, Интервал: {Interval}min", _userTimeZone.DisplayName, config.CheckIntervalMinutes);
        }

        private async Task StartReminderTimerAsync()
        {
            try
            {
                while (await _periodicTimer.WaitForNextTickAsync(_cts.Token))
                {
                    if (_disposed) break;
                    await CheckRemindersAsync(_cts.Token);
                }
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Таймер напоминанй остановлен корректно");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка таймера напоминанй");
            }
        }

        private async Task CheckRemindersAsync(CancellationToken cancellationToken)
        {
            if (_disposed) return;
            if (!await _checkLock.WaitAsync(0, cancellationToken))
                return;

            try
            {
                var users = await _userService.GetAllUsers();
                if (users == null || users.Count == 0)
                {
                    _logger.LogDebug("Пользователь не найден");
                    return;
                }

                var userLocalTime = TimeZoneInfo.ConvertTime(DateTime.UtcNow, _userTimeZone).TimeOfDay;

                foreach (var user in users)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (user == null) continue;
                    var mealTimes = await _userService.GetUserMealTimes(user.TelegramChatId);
                    if (mealTimes == null || mealTimes.Count == 0)
                    {
                        _logger.LogDebug("Пустой список приемов пищи {TelegramChatId}", user.TelegramChatId);
                        continue;
                    }
                    foreach (var meal in mealTimes.Where(m => m.IsActive))
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        if (meal == null) continue;
                        if (ShouldSendReminder(userLocalTime, meal))
                        {
                            await SendReminderAsync(user.TelegramChatId, meal, cancellationToken);
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Операция проверки напоминания отменена");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при проверке напоминаний");
            }
            finally
            {
                _checkLock.Release();
            }
        }

        private bool ShouldSendReminder(TimeSpan currentTime, MealTime meal)
        {
            var reminderTime = meal.Time - TimeSpan.FromMinutes(meal.ReminderMinutes);
            var timeWindowStart = reminderTime;
            var timeWindowEnd = reminderTime + TimeSpan.FromMinutes(1);

            return currentTime >= timeWindowStart && currentTime < timeWindowEnd ||
                   (meal.RemindAtTime && currentTime >= meal.Time && currentTime < meal.Time + TimeSpan.FromMinutes(1));
        }

        private async Task SendReminderAsync(long chatId, MealTime meal, CancellationToken cancellationToken)
        {
            try
            {
                var message = meal.ReminderMinutes > 0
                    ? $"🔔 Напоминание: через {meal.ReminderMinutes} минут ({meal.Time:hh\\:mm}) время {meal.Name}!"
                    : $"🔔 Время {meal.Name}! ({meal.Time:hh\\:mm})";

                await _botClient.SendMessage(
                    chatId: chatId,
                    text: message,
                    cancellationToken: cancellationToken);

                _logger.LogInformation("Напоминание отправлено на {ChatId} для {MealName}", chatId, meal.Name);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка отправки напоминания на {ChatId}", chatId);
            }
        }

        public void Dispose()
        {
            if (_disposed) return;

            _disposed = true;
            _cts.Cancel();
            _periodicTimer?.Dispose();
            _cts.Dispose();

            try
            {
                _timerTask?.GetAwaiter().GetResult();
            }
            catch (OperationCanceledException)
            {
                _logger.LogDebug("Операция отменена во время удаления");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка ожидания завершения таймера задачи ");
            }

            _logger.LogInformation("Обработчик напоминаний удален");
        }
    }
}