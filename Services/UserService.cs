using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using FoodPlannerBot.Core.Entities;
using FoodPlannerBot.Infrastructure.DataAccess;
using FoodPlannerBot.Infrastructure.DataAccess.Models;
using FoodPlannerBot.Infrastructure.DataAccess.Repository;
using LinqToDB;
using Microsoft.Extensions.Logging;

namespace FoodPlannerBot.Services
{
    public class UserService : IDisposable
    {
        private readonly IUserRepository _userRepository;
        private readonly IMealTimeRepository _mealTimeRepository;
        private readonly IDataContextFactory<ToDoDataContext> _factory;
        private readonly ILogger<UserService> _logger;
        private readonly ConcurrentDictionary<long, User> _usersCache = new();
        private readonly ConcurrentDictionary<long, List<MealTime>> _mealTimesCache = new();
        private readonly ConcurrentDictionary<long, ConcurrentDictionary<string, object>> _tempDataCache = new();
        public UserService(IUserRepository userRepository, IMealTimeRepository mealTimeRepository, IDataContextFactory<ToDoDataContext> factory, ILogger<UserService> logger)
        {
            _userRepository = userRepository;
            _mealTimeRepository = mealTimeRepository;
            _factory = factory;
            _logger = logger;
        }

        public async Task<User> GetOrCreateUser(long telegramChatId, string firstName, string lastName = null, string username = null)
        {
            try
            {
                if (telegramChatId <= 0) throw new ArgumentException("Неверный chat ID", nameof(telegramChatId));
                if (string.IsNullOrWhiteSpace(firstName)) throw new ArgumentException("Необходимо имя", nameof(firstName));
                firstName = WebUtility.HtmlEncode(firstName.Trim().Length > 100 ? firstName.Trim().Substring(0, 100) : firstName.Trim());
                lastName = lastName != null ? WebUtility.HtmlEncode(lastName.Trim().Length > 100 ? lastName.Trim().Substring(0, 100) : lastName.Trim()) : null;
                username = username != null ? WebUtility.HtmlEncode(username.Trim().Length > 50 ? username.Trim().Substring(0, 50) : username.Trim()) : null;

                if (_usersCache.TryGetValue(telegramChatId, out var cachedUser))
                    return cachedUser;

                var user = await _userRepository.GetOrCreateUser(telegramChatId, firstName, lastName, username);
                _usersCache[telegramChatId] = user;

                var mealTimes = await _mealTimeRepository.GetUserMealTimes(user.Id);
                _mealTimesCache[telegramChatId] = mealTimes?.ToList() ?? new List<MealTime>();

                _logger.LogDebug("Пользователь {ChatId} записан в кэш", telegramChatId);
                return user;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка получения/создания пользователя {telegramChatId}", telegramChatId);
                throw;
            }
        }

        public async Task<User> GetUser(long telegramChatId)
        {
            try
            {
                if (_usersCache.TryGetValue(telegramChatId, out var cachedUser))
                    return cachedUser;

                var user = await _userRepository.GetUserByChatId(telegramChatId);
                if (user != null)
                {
                    _usersCache[telegramChatId] = user;
                    var mealTimes = await _mealTimeRepository.GetUserMealTimes(user.Id);
                    _mealTimesCache[telegramChatId] = mealTimes ?? new List<MealTime>();
                }

                return user;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка получения пользователя {telegramChatId}", telegramChatId);
                return null;
            }
        }

        public async Task<bool> AddMealTime(long telegramChatId, MealTime mealTime)
        {
            try
            {
                if (mealTime == null) throw new ArgumentNullException(nameof(mealTime));
                if (string.IsNullOrWhiteSpace(mealTime.Name)) throw new ArgumentException("Необходимо название приема пищи");

                var existingMealTimes = await GetUserMealTimes(telegramChatId);
                var timeTolerance = TimeSpan.FromMinutes(30);

                if (existingMealTimes.Any(m => Math.Abs((m.Time - mealTime.Time).TotalMinutes) < timeTolerance.TotalMinutes))
                {
                    _logger.LogWarning("Временной конфликт для {telegramChatId}: {Time}", telegramChatId, mealTime.Time);
                    return false;
                }

                var user = await GetUser(telegramChatId);
                mealTime.UserId = user.Id;
                var result = await _mealTimeRepository.AddMealTime(mealTime);

                if (result)
                {
                    _mealTimesCache.AddOrUpdate(telegramChatId,
                    _ => new List<MealTime> { mealTime },
                    (_, existingList) =>
                    {
                        var newList = new List<MealTime>(existingList) { mealTime };
                        newList.Sort();
                        return newList;
                    });

                    _logger.LogInformation("Добавлено время приема пищи для {telegramChatId}: {MealName}", telegramChatId, mealTime.Name);
                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка добавления времени приема пищи для {telegramChatId}", telegramChatId);
                return false;
            }
        }

        public async Task<bool> UpdateMealTime(long telegramChatId, int mealIndex, string newName, TimeSpan newTime, bool? newIsActive = null)
        {
            try
            {
                _logger.LogInformation($"Обновление времени приема пищи для {telegramChatId}, index {mealIndex}");

                if (string.IsNullOrWhiteSpace(newName))
                    throw new ArgumentException("Необходимо название приема пищи");
                if (newName.Length > 50)
                    throw new ArgumentException("Название приема пищи слишком длинное");
                if (newTime < TimeSpan.Zero || newTime >= TimeSpan.FromHours(24))
                    throw new ArgumentException("Неверный тип времени приема пищи");

                var mealTimes = await GetUserMealTimes(telegramChatId);
                if (mealIndex < 0 || mealIndex >= mealTimes.Count)
                {
                    _logger.LogWarning($"Неправильный индекс: {mealIndex} для {telegramChatId}");
                    return false;
                }

                var mealTime = mealTimes[mealIndex];
                bool nameChanged = newName != mealTime.Name;
                bool timeChanged = newTime != mealTime.Time;
                bool statusChanged = newIsActive.HasValue && newIsActive.Value != mealTime.IsActive;

                if (!nameChanged && !timeChanged && !statusChanged)
                    return true;

                if (timeChanged)
                {
                    var timeTolerance = TimeSpan.FromMinutes(30);
                    if (mealTimes.Where((m, i) => i != mealIndex && m.IsActive)
                                .Any(m => Math.Abs((m.Time - newTime).TotalMinutes) < timeTolerance.TotalMinutes))
                    {
                        _logger.LogWarning($"Конфликт времени для {telegramChatId}: {newTime}");
                        return false;
                    }
                }

                var result = await _mealTimeRepository.UpdateMealTimeFields(
                    mealTime.Id,
                    newName,
                    newTime,
                    newIsActive ?? mealTime.IsActive
                );

                if (result)
                {
                    if (nameChanged) mealTime.Name = newName;
                    if (timeChanged) mealTime.Time = newTime;
                    if (statusChanged) mealTime.IsActive = newIsActive.Value;

                    if (timeChanged && _mealTimesCache.TryGetValue(telegramChatId, out var cachedMealTimes))
                    {
                        cachedMealTimes.Sort();
                    }

                    _logger.LogInformation($"Время приема пищи обновлено для {telegramChatId}: {newName}");
                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Ошибка при обновлении времени приема пищи для {telegramChatId}");
                return false;
            }
        }

        public async Task<bool> RemoveMealTime(long telegramChatId, int mealIndex)
        {
            try
            {
                var mealTimes = await GetUserMealTimes(telegramChatId);
                if (mealIndex < 0 || mealIndex >= mealTimes.Count)
                    return false;

                var mealTime = mealTimes[mealIndex];
                var result = await _mealTimeRepository.RemoveMealTime(mealTime.Id);

                if (result && _mealTimesCache.TryGetValue(telegramChatId, out var cachedMealTimes))
                {
                    var itemToRemove = cachedMealTimes.FirstOrDefault(m => m.Id == mealTime.Id);
                    if (itemToRemove != null)
                    {
                        cachedMealTimes.Remove(itemToRemove);
                    }
                    return true;
                }

                return false;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public async Task<List<MealTime>> GetUserMealTimes(long telegramChatId)
        {
            if (_mealTimesCache.TryGetValue(telegramChatId, out var cachedMealTimes) && cachedMealTimes != null)
                return cachedMealTimes;

            var user = await GetUser(telegramChatId);
            if (user == null) return new List<MealTime>();

            var mealTimes = await _mealTimeRepository.GetUserMealTimes(user.Id);
            mealTimes ??= new List<MealTime>();

            _mealTimesCache[telegramChatId] = mealTimes;
            return mealTimes;
        }

        public async Task<bool> UpdateUserState(long telegramChatId, string state)
        {
            var user = await GetUser(telegramChatId);
            if (user == null) return false;
            var result = await _userRepository.UpdateUserState(user.Id, state);
            if (result && _usersCache.TryGetValue(telegramChatId, out var cachedUser))
            {
                cachedUser.State = state;
            }
            return result;
        }

        public async Task<List<User>> GetAllUsers()
        {
            var users = await _userRepository.GetAllUsers();
            return users ?? new List<User>();
        }

        public async Task SetUserTempData(long telegramChatId, string key, object value)
        {

            if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("Необходим ключ");
            if (key.Length > 100) throw new ArgumentException("Ключ слишком длинный");

            var tempData = _tempDataCache.GetOrAdd(telegramChatId, _ => new ConcurrentDictionary<string, object>());
            tempData[key] = value;
        }
        public async Task<object> GetUserTempData(long telegramChatId, string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return null;

            if (_tempDataCache.TryGetValue(telegramChatId, out var tempData) &&
                tempData.TryGetValue(key, out var value))
                return value;

            return null;
        }
        public async Task RemoveUserTempData(long telegramChatId, string key)
        {
            if (_tempDataCache.TryGetValue(telegramChatId, out var tempData))
            {
                tempData.TryRemove(key, out _);
            }
        }

        public async Task<bool> ToggleMealTime(long telegramChatId, int mealIndex)
        {
            try
            {
                var mealTimes = await GetUserMealTimes(telegramChatId);
                if (mealIndex < 0 || mealIndex >= mealTimes.Count)
                {
                    _logger.LogWarning($"Неправильный индекс: {mealIndex} для {telegramChatId}");
                    return false;
                }

                var mealTime = mealTimes[mealIndex];
                var newStatus = !mealTime.IsActive;

                using var dbContext = _factory.CreateDataContext();

                var affectedRows = await dbContext.MealTimes
                    .Where(m => m.Id == mealTime.Id)
                    .Set(m => m.IsActive, newStatus)
                    .UpdateAsync();

                if (affectedRows > 0)
                {
                    mealTime.IsActive = newStatus;

                    if (_mealTimesCache.TryGetValue(telegramChatId, out var cachedMealTimes))
                    {
                        if (mealIndex < cachedMealTimes.Count)
                        {
                            cachedMealTimes[mealIndex].IsActive = newStatus;
                        }
                        else
                        {
                            var cachedMealTime = cachedMealTimes.FirstOrDefault(m => m.Id == mealTime.Id);
                            if (cachedMealTime != null)
                            {
                                cachedMealTime.IsActive = newStatus;
                            }
                            else
                            {
                                _mealTimesCache.TryRemove(telegramChatId, out _);
                                await GetUserMealTimes(telegramChatId);
                            }
                        }
                    }
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Ошибка переключения времени приема пищи для {telegramChatId}, индекс {mealIndex}");
                return false;
            }
        }
        
        public async Task<bool> HasUserConfiguredMeals(long telegramChatId)
        {
            if (_mealTimesCache.TryGetValue(telegramChatId, out var cachedMealTimes) && cachedMealTimes?.Count > 0)
                return true;

            var user = await GetUser(telegramChatId);
            if (user == null) return false;

            var mealTimesFromDb = await _mealTimeRepository.GetUserMealTimes(user.Id);
            var hasMeals = mealTimesFromDb?.Count > 0;

            _mealTimesCache[telegramChatId] = mealTimesFromDb ?? new List<MealTime>();
            return hasMeals;
        }

        public async Task<bool> ClearAllUserMealTimes(long telegramChatId)
        {
            try
            {
                var user = await GetUser(telegramChatId);
                if (user != null)
                {
                    var result = await _mealTimeRepository.DeleteAllUserMealTimes(user.Id);
                    if (!result) return false;
                }

                _mealTimesCache.TryRemove(telegramChatId, out _);
                _tempDataCache.TryRemove(telegramChatId, out _);
                await UpdateUserState(telegramChatId, "main");
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public async Task<bool> UpdateMealTimeReminderSettings(long telegramChatId, int mealIndex, int reminderMinutes, bool remindAtTime)
        {
            if (reminderMinutes < 0 || reminderMinutes > 120)
            {
                _logger.LogWarning("Неверный ввод времени напоминания: {ReminderMinutes}", reminderMinutes);
                return false;
            }

            if (mealIndex < 0)
            {
                _logger.LogWarning("Неверный индекс приема пищи: {MealIndex}", mealIndex);
                return false;
            }

            var mealTimes = await GetUserMealTimes(telegramChatId);
            if (mealIndex < 0 || mealIndex >= mealTimes.Count)
                return false;

            var mealTime = mealTimes[mealIndex];
            var result = await _mealTimeRepository.UpdateMealTimeReminderSettings(
                mealTime.Id, reminderMinutes, remindAtTime, mealTime.IsActive);

            if (result && _mealTimesCache.TryGetValue(telegramChatId, out var cachedMealTimes))
            {
                var cachedMealTime = cachedMealTimes.FirstOrDefault(m => m.Id == mealTime.Id);
                if (cachedMealTime != null)
                {
                    cachedMealTime.ReminderMinutes = reminderMinutes;
                    cachedMealTime.RemindAtTime = remindAtTime;
                }
            }

            return result;
        }

        public async Task<bool> SetReminderTimeForAllMeals(long telegramChatId, int reminderMinutes)
        {
            try
            {
                var mealTimes = await GetUserMealTimes(telegramChatId);
                var user = await GetUser(telegramChatId);
                if (user == null) return false;

                foreach (var mealTime in mealTimes)
                {
                    var result = await _mealTimeRepository.UpdateMealTimeReminderSettings(
                    mealTime.Id, reminderMinutes, mealTime.RemindAtTime, mealTime.IsActive);
                    if (!result) return false;
                }

                if (_mealTimesCache.TryGetValue(telegramChatId, out var cachedMealTimes))
                {
                    foreach (var mealTime in cachedMealTimes)
                    {
                        mealTime.ReminderMinutes = reminderMinutes;
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка установки времени напомимания {telegramChatId}", telegramChatId);
                return false;
            }
        }
        public async Task ForceRefreshCache(long telegramChatId)
        {
            _mealTimesCache.TryRemove(telegramChatId, out _);
            _usersCache.TryRemove(telegramChatId, out _);
            await GetUser(telegramChatId);
        }

        public void Dispose()
        {
            try
            {
                _usersCache.Clear();
                _mealTimesCache.Clear();
                _tempDataCache.Clear();
                _logger.LogInformation("Завершение работы UserService...");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при освобождении UserService");
            }
        }
    }
}