using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using FoodPlannerBot.Core.Entities;

namespace FoodPlannerBot.Helpers
{
    public static class MessageHelper
    {
        public static string GetWelcomeMessage(string firstName, bool hasConfiguredMeals = false)
        {
            var safeFirstName = EscapeHtml(firstName);
            var message = $"👋 Привет, {safeFirstName}! Я твой помощник по планированию питания.\n\n";

            if (hasConfiguredMeals)
            {
                message += "<b>✨ Что я умею:</b>\n" +
                           "• Составлять план питания на день или даже на неделю\n" +
                           "• Напоминать о приемах пищи\n" +
                           "• Хранить коллекцию рецептов\n" +
                           "• Вести умный список покупок\n\n" +
                           "Используй меню или команды для навигации!";
            }
            else
            {
                message += "Давай настроим твой рацион! Я помогу:\n" +
                           "• Спланировать приемы пищи 🍽\n" +
                           "• Найти рецепты по вкусу 🍳\n" +
                           "• Составлять список покупок 🛒\n" +
                           "• Напоминать о еде ⏰\n\n" +
                           "Нажми <b>🍽 Настроить приемы пищи</b> чтобы начать!";
            }
            return message;
        }

        public static string GetMealTimesMessage(List<MealTime> mealTimes)
        {
            if (mealTimes.Count == 0)
            {
                return "📋 У вас пока нет настроенных приемов пищи.\n\n" +
                       "Используйте кнопку '➕ Добавить прием пищи' для настройки.";
            }

            var message = "📋 Ваши приемы пищи:\n\n";

            for (int i = 0; i < mealTimes.Count; i++)
            {
                var meal = mealTimes[i];
                var status = meal.IsActive ? "✅" : "❌";
                string reminderInfo;
                if (meal.ReminderMinutes == 0 && meal.RemindAtTime)
                {
                    reminderInfo = " (напоминание в момент события)";
                }
                else if (meal.ReminderMinutes > 0)
                {
                    reminderInfo = $" (напоминание за {meal.ReminderMinutes} мин)";
                }
                else
                {
                    reminderInfo = "";
                }

                message += $"{i + 1}. 🕐 {meal.Time:hh\\:mm} - {EscapeHtml(meal.Name)} {status}{reminderInfo}\n";
            }

            message += $"\n📊 Всего приемов пищи: {mealTimes.Count}\n";
            message += "💡 Нажмите '✏️ Управление приемами пищи' для редактирования";

            return message;
        }

        public static string GetEditMealsMessage(List<MealTime> mealTimes)
        {
            var message = "✏️ Управление приемами пищи:\n\n";
            message += "Выберите действие для каждого приема пищи:\n\n";

            for (int i = 0; i < mealTimes.Count; i++)
            {
                var meal = mealTimes[i];
                message += $"{i + 1}. 🕐 {meal.Time:hh\\:mm} - {EscapeHtml(meal.Name)} {(meal.IsActive ? "🔔" : "🔕")}\n";
            }

            return message;
        }

        public static string GetRemindersMessage()
        {
            return "⚙️ Настройки напоминаний:\n\n" +
                   "• ✅ Включить все - активировать все напоминания\n" +
                   "• ❌ Выключить все - отключить все напоминания\n" +
                   "• ⏰ Настроить время - установить время напоминания для всех приемов пищи\n\n" +
                   "💡 Для индивидуальной настройки каждого напоминания используйте раздел '📋 Мои приемы пищи' → '✏️ Управление'";
        }
        public static string GetSingleMealDetailsMessage(MealTime mealTime)
        {
            return $"📋 Детали приема пищи\n\n" +
                   $"🍽 Название: {EscapeHtml(mealTime.Name)}\n" +
                   $"🕐 Время: {mealTime.Time:hh\\:mm}\n" +
                   $"🔔 Статус: {(mealTime.IsActive ? "Включено" : "Выключено")}\n" +
                   $"⏰ Напоминание: {(mealTime.ReminderMinutes > 0 ? $"за {mealTime.ReminderMinutes} минут" : "в момент времени")}\n\n" +
                   "Выберите что хотите изменить:";
        }
        public static string GetMealAddedMessage(string mealName, TimeSpan time)
        {
            return $"✅ Отлично! Прием пищи '{mealName}' добавлен на {time:hh\\:mm}";
        }

        public static string GetMealDeletedMessage(string mealName)
        {
            return $"🗑️ Прием пищи '{EscapeHtml(mealName)}' удален";
        }

        public static string GetTimeConflictMessage(TimeSpan time)
        {
            return $"❌ Время {time:hh\\:mm} уже занято другим приемом пищи. Пожалуйста, выберите другое время.";
        }

        public static string GetReminderSetMessage(string mealName, int minutes)
        {
            if (minutes == 0)
                return $"🔔 Напоминание для '{EscapeHtml(mealName)}' установлено на момент события";
            else
                return $"⏰ Напоминание для '{EscapeHtml(mealName)}' установлено за {minutes} минут";
        }

        public static string GetMealPlanMessage(List<MealPlan> mealPlans, DateOnly date)
        {
            if (mealPlans == null || mealPlans.Count == 0)
            {
                return $"📅 На {date:dd.MM.yyyy} план питания не составлен.\n\n" +
                       "Используйте '📅 Добавить в план' чтобы добавить рецепты.";
            }

            var message = $"📅 План питания на {date:dd.MM.yyyy}:\n\n";
            var groupedByMealType = mealPlans.GroupBy(mp => mp.MealType);

            foreach (var group in groupedByMealType)
            {
                var mealTypeName = GetMealTypeDisplayName(group.Key);
                message += $"🍽 {mealTypeName}:\n";

                foreach (var planItem in group)
                {
                    if (planItem.Recipe != null)
                    {
                        message += $"• {EscapeHtml(planItem.Recipe.Title)} ({planItem.Recipe.PreparationTime} мин)\n";
                    }
                }
                message += "\n";
            }

            return message;
        }

        public static string GetDeletePlanConfirmationMessage()
        {
            return "❓ Вы уверены, что хотите удалить этот прием пищи из плана питания?";
        }

        public static string GetPlanDeletedMessage()
        {
            return "✅ Прием пищи успешно удален из плана питания.";
        }

        public static string GetPlanDeleteFailedMessage()
        {
            return "❌ Не удалось удалить прием пищи из плана питания.";
        }

        private static string GetMealTypeDisplayName(string mealType)
        {
            return mealType switch
            {
                "breakfast" => "Завтрак",
                "lunch" => "Обед",
                "dinner" => "Ужин",
                "snack" => "Перекус",
                _ => mealType
            };
        }

        // Используем для экранирования во всем проекте
        public static string EscapeHtml(string text)
        {
            if (string.IsNullOrEmpty(text))
                return text;

            var result = new StringBuilder();

            foreach (char c in text)
            {
                switch (c)
                {
                    case '&':
                        result.Append("&amp;");
                        break;
                    case '<':
                        result.Append("&lt;");
                        break;
                    case '>':
                        result.Append("&gt;");
                        break;
                    case '"':
                        result.Append("&quot;");
                        break;
                    case '\'':
                        result.Append("&#39;");
                        break;
                    default:
                        result.Append(c);
                        break;
                }
            }

            return result.ToString();
        }
    }
}