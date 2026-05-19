using DebugOman.Domain.Entities;

namespace DebugOman.Application.Interfaces
{
    public interface ISettingsService
    {
        SiteSettings GetSettings();
        Task<SiteSettings> GetSettingsAsync();
        Task<SiteSettings> UpdateSettingsAsync(SiteSettings settings);
        Task<T> GetSettingValueAsync<T>(string settingName, T defaultValue = default);
        Task<bool> UpdateSettingAsync(string settingName, object value);
        Task<Dictionary<string, object>> GetAllSettingsAsync();
        Task<bool> ResetToDefaultAsync();
        Task<bool> BackupSettingsAsync(string backupPath);
        Task<bool> RestoreSettingsFromBackupAsync(string backupPath);
        Task<bool> ValidateSettingsAsync(SiteSettings settings);
        Task<string> ExportSettingsAsJsonAsync();
        Task<bool> ImportSettingsFromJsonAsync(string json);
    }
}