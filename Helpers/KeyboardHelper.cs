using Telegram.Bot.Types.ReplyMarkups;
using FoodPlannerBot.Core.Entities;
using System.Collections.Generic;
using System.Linq;

namespace FoodPlannerBot.Helpers
{
    public static class KeyboardHelper
    {
        public static ReplyKeyboardMarkup GetMainMenuKeyboard(bool hasConfiguredMeals = false)
        {
            var buttons = new List<KeyboardButton[]>();

            if (!hasConfiguredMeals)
            {
                buttons.Add(new KeyboardButton[] { "🍽 Настроить приемы пищи" });
            }
            buttons.Add(new KeyboardButton[] { "📋 Мои приемы пищи", "➕ Добавить прием пищи" });
            buttons.Add(new KeyboardButton[] { "⏰ Напоминания", "🍳 Рецепты" });
            buttons.Add(new KeyboardButton[] { "📅 Добавить в план", "👀 Посмотреть план" }); // ← Изменено!
            buttons.Add(new KeyboardButton[] { "🛒 Список покупок" });

            return new ReplyKeyboardMarkup(buttons)
            {
                ResizeKeyboard = true
            };
        }

        public static ReplyKeyboardMarkup GetMealCountKeyboard()
        {
            return new ReplyKeyboardMarkup(new[]
            {
                new KeyboardButton[] { "3", "4", "5" },
                new KeyboardButton[] { "6", "7", "8" }
            })
            {
                ResizeKeyboard = true,
                OneTimeKeyboard = true
            };
        }

        public static ReplyKeyboardMarkup GetBackKeyboard()
        {
            return new ReplyKeyboardMarkup(new[]
            {
                new KeyboardButton[] { "◀️ Назад" }
            })
            {
                ResizeKeyboard = true
            };
        }

        public static InlineKeyboardMarkup GetMealTimesKeyboard(List<MealTime> mealTimes)
        {
            var buttons = new List<InlineKeyboardButton[]>();

            buttons.Add(new[]
            {
                InlineKeyboardButton.WithCallbackData("✏️ Редактировать", "edit_meals_list")
            });

            buttons.Add(new[] { InlineKeyboardButton.WithCallbackData("◀️ Назад", "back_to_main") });

            return new InlineKeyboardMarkup(buttons);
        }

        public static InlineKeyboardMarkup GetEditMealsKeyboard(List<MealTime> mealTimes)
        {
            var buttons = new List<InlineKeyboardButton[]>();

            for (int i = 0; i < mealTimes.Count; i++)
            {
                var meal = mealTimes[i];

                buttons.Add(new[]
                {
                    InlineKeyboardButton.WithCallbackData($"✏️ {i+1}", $"edit_meal_{i}"),
                    InlineKeyboardButton.WithCallbackData(meal.IsActive ? "🔔" : "🔕", $"toggle_meal_{i}"),
                    InlineKeyboardButton.WithCallbackData("🗑️", $"delete_meal_{i}")
                });
            }

            buttons.Add(new[]
            {
                InlineKeyboardButton.WithCallbackData("➕ Добавить прием", "add_new_meal")
            });

            buttons.Add(new[]
            {
                InlineKeyboardButton.WithCallbackData("◀️ Назад", "back_to_meals_list")
            });

            return new InlineKeyboardMarkup(buttons);
        }

        public static InlineKeyboardMarkup GetEditSingleMealKeyboard(int mealIndex)
        {
            return new InlineKeyboardMarkup(new[]
            {
                new[]
                {
                    InlineKeyboardButton.WithCallbackData("✏️ Название", $"edit_name_{mealIndex}"),
                    InlineKeyboardButton.WithCallbackData("🕐 Время", $"edit_time_{mealIndex}")
                },
                new[]
                {
                    InlineKeyboardButton.WithCallbackData("⏰ Напоминание", $"edit_reminder_{mealIndex}")
                },
                new[]
                {
                    InlineKeyboardButton.WithCallbackData("◀️ Назад", "back_to_edit_list")
                }
            });
        }

        public static InlineKeyboardMarkup GetRemindersKeyboard()
        {
            return new InlineKeyboardMarkup(new[]
            {
                new[]
                {
                    InlineKeyboardButton.WithCallbackData("✅ Вкл все", "enable_all"),
                    InlineKeyboardButton.WithCallbackData("❌ Выкл все", "disable_all")
                },
                new[]
                {
                    InlineKeyboardButton.WithCallbackData("⏰ Настроить время", "set_reminder_time")
                },
                new[]
                {
                    InlineKeyboardButton.WithCallbackData("◀️ Назад", "back_to_main")
                }
            });
        }

        public static ReplyKeyboardMarkup GetReminderTimeKeyboard()
        {
            return new ReplyKeyboardMarkup(new[]
            {
                new KeyboardButton[] { "0", "15" },
                new KeyboardButton[] { "30", "60"},
                new KeyboardButton[] { "◀️ Назад" }
            })
            {
                ResizeKeyboard = true,
                OneTimeKeyboard = true
            };
        }

        public static InlineKeyboardMarkup GetReminderSettingsKeyboard(int mealIndex)
        {
            return new InlineKeyboardMarkup(new[]
            {
                new[]
                {
                    InlineKeyboardButton.WithCallbackData("0 мин (момент)", $"set_reminder_0_{mealIndex}"),
                    InlineKeyboardButton.WithCallbackData("15 мин", $"set_reminder_15_{mealIndex}")
                },
                new[]
                {
                    InlineKeyboardButton.WithCallbackData("30 мин", $"set_reminder_30_{mealIndex}"),
                    InlineKeyboardButton.WithCallbackData("60 мин", $"set_reminder_60_{mealIndex}")
                },
                new[]
                {
                    InlineKeyboardButton.WithCallbackData("◀️ Назад", $"back_to_edit_{mealIndex}")
                }
            });
        }

        public static InlineKeyboardMarkup GetConfirmationKeyboard(string action, string id = "0")
        {
            return new InlineKeyboardMarkup(new[]
            {
                new[]
                {
                    InlineKeyboardButton.WithCallbackData("✅ Да", $"{action}_confirm_{id}"),
                    InlineKeyboardButton.WithCallbackData("❌ Нет", $"{action}_cancel_{id}")
                }
            });
        }
        public static ReplyKeyboardMarkup GetDateSelectionKeyboard()
        {
            var dates = new List<KeyboardButton[]>();
            var today = DateTime.Today;

            for (int i = 0; i < 7; i++)
            {
                var date = today.AddDays(i);
                dates.Add(new KeyboardButton[] { date.ToString("dd.MM.yyyy") });
            }

            dates.Add(new KeyboardButton[] { "◀️ Назад" });

            return new ReplyKeyboardMarkup(dates)
            {
                ResizeKeyboard = true,
                OneTimeKeyboard = true
            };
        }

        public static ReplyKeyboardMarkup GetMealTypesKeyboard()
        {
            return new ReplyKeyboardMarkup(new[]
            {
                new KeyboardButton[] { "🍳 Завтрак", "🍲 Обед" },
                new KeyboardButton[] { "🍽 Ужин", "🍰 Перекус" },
                new KeyboardButton[] { "◀️ Назад" }
            })
            {
                ResizeKeyboard = true
            };
        }

        public static InlineKeyboardMarkup GetBackToMainKeyboard()
        {
            return new InlineKeyboardMarkup(new[]
            {
                new[]
                {
                    InlineKeyboardButton.WithCallbackData("◀️ Назад", "back_to_main")
                }
            });
        }

        public static InlineKeyboardMarkup GetShoppingListActionsKeyboard()
        {
            return new InlineKeyboardMarkup(new[]
            {
                new[]
                {
                    InlineKeyboardButton.WithCallbackData("🧹 Очистить купленное", "clear_purchased"),
                    InlineKeyboardButton.WithCallbackData("🔄 Обновить", "refresh_shopping_list")
                },
                new[]
                {
                    InlineKeyboardButton.WithCallbackData("◀️ В меню", "back_to_main")
                }
            });
        }

        public static ReplyKeyboardMarkup GetQuantityKeyboard()
        {
            return new ReplyKeyboardMarkup(new[]
            {
                new KeyboardButton[] { "100 г", "200 г", "500 г" },
                new KeyboardButton[] { "1 шт", "2 шт", "5 шт" },
                new KeyboardButton[] { "1 л", "0.5 л", "Пакет" },
                new KeyboardButton[] { "Пропустить", "◀️ Назад" }
            })
            {
                ResizeKeyboard = true,
                OneTimeKeyboard = true
            };
        }

        public static InlineKeyboardMarkup GetRecipeActionsKeyboard(int recipeIndex)
        {
            return new InlineKeyboardMarkup(new[]
            {
                new[]
                {
                    InlineKeyboardButton.WithCallbackData("🛒 Добавить ингридиенты в список покупок", $"add_to_shopping_{recipeIndex}")
                }
            });
        }
        public static ReplyKeyboardMarkup GetShoppingListManagementKeyboard()
        {
            return new ReplyKeyboardMarkup(new[]
            {
                new KeyboardButton[] { "📋 Посмотреть список", "🧹 Очистить весь список", },
                new KeyboardButton[] { "➕ Добавить вручную", "🍳 Добавить из рецепта" },
                new KeyboardButton[] { "◀️ В меню" }
            })
            {
                ResizeKeyboard = true
            };
        }
        public static InlineKeyboardMarkup GetShoppingListInlineKeyboard(List<ShoppingListItem> items)
        {
            var buttons = new List<InlineKeyboardButton[]>();

            foreach (var item in items)
            {
                var status = item.IsPurchased ? "✅" : "⬜";
                var buttonText = $"{status} {TruncateText(item.IngredientName, 25)}";

                buttons.Add(new[]
                {
                    InlineKeyboardButton.WithCallbackData(buttonText, $"toggle_purchased_{item.Id}")
                });
            }

            if (items.Count > 0)
            {
                buttons.Add(new[] { InlineKeyboardButton.WithCallbackData("──────────────────", "ignore") });
            }

            buttons.Add(new[]
            {
                InlineKeyboardButton.WithCallbackData("🧹 Очистить купленное", "clear_purchased"),
                InlineKeyboardButton.WithCallbackData("🔄 Обновить список", "refresh_shopping_list")
            });

            buttons.Add(new[]
            {
                InlineKeyboardButton.WithCallbackData("◀️ В меню", "back_to_main")
            });

            return new InlineKeyboardMarkup(buttons);
        }

        // Вспомогательный метод для обрезки длинного текста
        private static string TruncateText(string text, int maxLength)
        {
            if (string.IsNullOrEmpty(text)) return text;
            return text.Length <= maxLength ? text : text.Substring(0, maxLength - 3) + "...";
        }
        public static InlineKeyboardMarkup GetMealPlanActionsKeyboard(List<MealPlan> mealPlans)
        {
            var buttons = new List<InlineKeyboardButton[]>();

            foreach (var plan in mealPlans)
            {
                buttons.Add(new[]
                {
                    InlineKeyboardButton.WithCallbackData(
                        $"🗑️ Удалить {GetMealTypeDisplayName(plan.MealType)}",
                        $"delete_plan_{plan.Id}")
                });
            }

            buttons.Add(new[]
            {
                InlineKeyboardButton.WithCallbackData("◀️ Назад", "back_to_main")
            });

            return new InlineKeyboardMarkup(buttons);
        }

        public static InlineKeyboardMarkup GetDeletePlanConfirmationKeyboard(int mealPlanId)
        {
            return new InlineKeyboardMarkup(new[]
            {
                new[]
                {
                    InlineKeyboardButton.WithCallbackData("✅ Да", $"confirm_delete_plan_{mealPlanId}"),
                    InlineKeyboardButton.WithCallbackData("❌ Нет", $"cancel_delete_plan_{mealPlanId}")
                }
            });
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
    }
}