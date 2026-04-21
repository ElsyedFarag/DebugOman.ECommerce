using DebugOman.Domain.Entities;

namespace DebugOman.Application.Interfaces
{
    public interface ISystemSettingService
    {
        // Basic CRUD
        Task<SystemSetting> GetByIdAsync(int id);
        Task<IEnumerable<SystemSetting>> GetAllAsync();
        Task<SystemSetting> CreateAsync(SystemSetting setting);
        Task UpdateAsync(SystemSetting setting);
        Task DeleteAsync(int id);

        // Get settings by key
        Task<SystemSetting?> GetByKeyAsync(string key);
        Task<string> GetValueAsync(string key, string defaultValue = "");
        Task<T> GetValueAsync<T>(string key, T defaultValue);

        // Bulk operations
        Task UpdateSettingsAsync(Dictionary<string, string> settings);
        Task<IEnumerable<SystemSetting>> GetSettingsByCategoryAsync(string category);
        Task<IEnumerable<SystemSetting>> GetSettingsByGroupAsync(string groupName);

        // Cache management
        Task RefreshCacheAsync();
        void ClearCache();

        // Groups
        Task<IEnumerable<SystemSettingGroup>> GetAllGroupsAsync();
        Task<SystemSettingGroup> CreateGroupAsync(SystemSettingGroup group);
        Task UpdateGroupAsync(SystemSettingGroup group);
        Task DeleteGroupAsync(int id);

        // Export/Import
        Task<byte[]> ExportSettingsAsync();
        Task ImportSettingsAsync(byte[] data);

        // Initialize default settings
        Task InitializeDefaultSettingsAsync();
    }
}