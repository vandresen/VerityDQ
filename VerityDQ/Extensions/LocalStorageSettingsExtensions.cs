using Blazored.LocalStorage;
using VerityDQ.Application.Models;

namespace VerityDQ.Extensions
{
    public static class LocalStorageSettingsExtensions
    {
        private const string SettingsKey = "VerityDQ.UserSettings";

        public static async Task<UserConnectionSettings?> GetSettingsAsync(
            this ILocalStorageService localStorage) =>
            await localStorage.GetItemAsync<UserConnectionSettings>(SettingsKey);

        public static async Task<UserConnectionSettings> GetOpenAISettingsAsync(
            this ILocalStorageService localStorage)
        {
            var settings = await localStorage.GetSettingsAsync();

            if (settings is null ||
                string.IsNullOrWhiteSpace(settings.OpenAIApiKey))
            {
                throw new InvalidOperationException(
                    "Please enter your OpenAI API key in Database Settings.");
            }

            return settings;
        }

        public static async Task SaveSettingsAsync(
            this ILocalStorageService localStorage,
            UserConnectionSettings settings) =>
            await localStorage.SetItemAsync(SettingsKey, settings);
    }
}
