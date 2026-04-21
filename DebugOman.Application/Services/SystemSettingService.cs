using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.Text;
using System.Text.Json;

namespace DebugOman.Application.Services
{
    public class SystemSettingService : ISystemSettingService
    {
        private readonly IRepository<SystemSetting> _settingRepository;
        private readonly IRepository<SystemSettingGroup> _groupRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMemoryCache _cache;
        private const string CacheKey = "SystemSettings";

        public SystemSettingService(
            IRepository<SystemSetting> settingRepository,
            IRepository<SystemSettingGroup> groupRepository,
            IUnitOfWork unitOfWork,
            IMemoryCache cache)
        {
            _settingRepository = settingRepository;
            _groupRepository = groupRepository;
            _unitOfWork = unitOfWork;
            _cache = cache;
        }

        // ========================
        // Basic CRUD
        // ========================

        public async Task<SystemSetting> GetByIdAsync(int id)
        {
            return await _settingRepository.GetByIdAsync(id) ?? new SystemSetting();
        }

        public async Task<IEnumerable<SystemSetting>> GetAllAsync()
        {
            return await _settingRepository.GetAllAsync(
                orderBy: q => q.OrderBy(s => s.Category).ThenBy(s => s.DisplayOrder),
                asNoTracking: true);
        }

        public async Task<SystemSetting> CreateAsync(SystemSetting setting)
        {
            if (await _settingRepository.ExistsAsync(s => s.Key == setting.Key))
                throw new Exception($"Setting with key '{setting.Key}' already exists");

            setting.CreatedAt = DateTime.UtcNow;
            await _settingRepository.AddAsync(setting);
            await _unitOfWork.SaveChangesAsync();
            await RefreshCacheAsync();

            return setting;
        }

        public async Task UpdateAsync(SystemSetting setting)
        {
            var existing = await _settingRepository.GetByIdAsync(setting.Id);
            if (existing == null)
                throw new Exception("Setting not found");

            existing.Value = setting.Value;
            existing.Description = setting.Description;
            existing.IsActive = setting.IsActive;
            existing.UpdatedAt = DateTime.UtcNow;
            existing.UpdatedBy = setting.UpdatedBy;

            _settingRepository.Update(existing);
            await _unitOfWork.SaveChangesAsync();
            await RefreshCacheAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var setting = await _settingRepository.GetByIdAsync(id);
            if (setting != null)
            {
                _settingRepository.Delete(setting);
                await _unitOfWork.SaveChangesAsync();
                await RefreshCacheAsync();
            }
        }

        // ========================
        // Get settings by key
        // ========================

        public async Task<SystemSetting?> GetByKeyAsync(string key)
        {
            var settings = await GetCachedSettingsAsync();
            return settings.FirstOrDefault(s => s.Key == key);
        }

        public async Task<string> GetValueAsync(string key, string defaultValue = "")
        {
            var setting = await GetByKeyAsync(key);
            if (setting == null || !setting.IsActive)
                return defaultValue;

            return setting.Value;
        }

        public async Task<T> GetValueAsync<T>(string key, T defaultValue)
        {
            var value = await GetValueAsync(key, "");
            if (string.IsNullOrEmpty(value))
                return defaultValue;

            try
            {
                var setting = await GetByKeyAsync(key);
                if (setting == null)
                    return defaultValue;

                return setting.DataType?.ToLower() switch
                {
                    "int" => (T)Convert.ChangeType(int.Parse(value), typeof(T)),
                    "bool" => (T)Convert.ChangeType(bool.Parse(value), typeof(T)),
                    "decimal" => (T)Convert.ChangeType(decimal.Parse(value), typeof(T)),
                    "json" => JsonSerializer.Deserialize<T>(value) ?? defaultValue,
                    _ => (T)Convert.ChangeType(value, typeof(T))
                };
            }
            catch
            {
                return defaultValue;
            }
        }

        // ========================
        // Bulk operations
        // ========================

        public async Task UpdateSettingsAsync(Dictionary<string, string> settings)
        {
            foreach (var kvp in settings)
            {
                var setting = await GetByKeyAsync(kvp.Key);
                if (setting != null)
                {
                    setting.Value = kvp.Value;
                    setting.UpdatedAt = DateTime.UtcNow;
                    _settingRepository.Update(setting);
                }
            }
            await _unitOfWork.SaveChangesAsync();
            await RefreshCacheAsync();
        }

        public async Task<IEnumerable<SystemSetting>> GetSettingsByCategoryAsync(string category)
        {
            var settings = await GetCachedSettingsAsync();
            return settings.Where(s => s.Category == category && s.IsActive);
        }

        public async Task<IEnumerable<SystemSetting>> GetSettingsByGroupAsync(string groupName)
        {
            var settings = await GetCachedSettingsAsync();
            return settings.Where(s => s.GroupName == groupName && s.IsActive);
        }

        // ========================
        // Cache management
        // ========================

        public async Task RefreshCacheAsync()
        {
            var settings = await _settingRepository.GetAllAsync(
                predicate: s => s.IsActive,
                asNoTracking: true);

            _cache.Set(CacheKey, settings.ToList(), TimeSpan.FromHours(1));
        }

        public void ClearCache()
        {
            _cache.Remove(CacheKey);
        }

        private async Task<List<SystemSetting>> GetCachedSettingsAsync()
        {
            if (_cache.TryGetValue(CacheKey, out List<SystemSetting> cachedSettings))
                return cachedSettings;

            var settings = await _settingRepository.GetAllAsync(
                predicate: s => s.IsActive,
                asNoTracking: true);

            var settingsList = settings.ToList();
            _cache.Set(CacheKey, settingsList, TimeSpan.FromHours(1));

            return settingsList;
        }

        // ========================
        // Groups
        // ========================

        public async Task<IEnumerable<SystemSettingGroup>> GetAllGroupsAsync()
        {
            return await _groupRepository.GetAllAsync(
                orderBy: q => q.OrderBy(g => g.DisplayOrder),
                include: q => q.Include(g => g.Settings),
                asNoTracking: true);
        }

        public async Task<SystemSettingGroup> CreateGroupAsync(SystemSettingGroup group)
        {
            await _groupRepository.AddAsync(group);
            await _unitOfWork.SaveChangesAsync();
            return group;
        }

        public async Task UpdateGroupAsync(SystemSettingGroup group)
        {
            var existing = await _groupRepository.GetByIdAsync(group.Id);
            if (existing == null)
                throw new Exception("Group not found");

            existing.Name = group.Name;
            existing.Description = group.Description;
            existing.Icon = group.Icon;
            existing.DisplayOrder = group.DisplayOrder;
            existing.IsActive = group.IsActive;

            _groupRepository.Update(existing);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task DeleteGroupAsync(int id)
        {
            var group = await _groupRepository.GetByIdAsync(id);
            if (group != null)
            {
                _groupRepository.Delete(group);
                await _unitOfWork.SaveChangesAsync();
            }
        }

        // ========================
        // Export/Import
        // ========================

        public async Task<byte[]> ExportSettingsAsync()
        {
            var settings = await GetAllAsync();
            var json = JsonSerializer.Serialize(settings.Select(s => new
            {
                s.Key,
                s.Value,
                s.Description,
                s.Category,
                s.DataType,
                s.GroupName
            }), new JsonSerializerOptions { WriteIndented = true });

            return Encoding.UTF8.GetBytes(json);
        }

        public async Task ImportSettingsAsync(byte[] data)
        {
            var json = Encoding.UTF8.GetString(data);
            var imported = JsonSerializer.Deserialize<List<dynamic>>(json);

            if (imported == null) return;

            foreach (var item in imported)
            {
                string key = item.GetProperty("Key").GetString();
                string value = item.GetProperty("Value").GetString();

                var setting = await GetByKeyAsync(key);
                if (setting != null)
                {
                    setting.Value = value;
                    setting.UpdatedAt = DateTime.UtcNow;
                    _settingRepository.Update(setting);
                }
            }

            await _unitOfWork.SaveChangesAsync();
            await RefreshCacheAsync();
        }

        // ========================
        // Initialize default settings
        // ========================

        public async Task InitializeDefaultSettingsAsync()
        {
            // Check if settings already exist
            if (await _settingRepository.ExistsAsync())
                return;

            // Create groups first
            var groups = new[]
            {
                new SystemSettingGroup { Name = "General", DisplayOrder = 1, Icon = "bi-gear", Description = "General system settings", IsActive = true },
                new SystemSettingGroup { Name = "Email", DisplayOrder = 2, Icon = "bi-envelope", Description = "Email configuration", IsActive = true },
                new SystemSettingGroup { Name = "Payment", DisplayOrder = 3, Icon = "bi-credit-card", Description = "Payment gateway settings", IsActive = true },
                new SystemSettingGroup { Name = "Shipping", DisplayOrder = 4, Icon = "bi-truck", Description = "Shipping settings", IsActive = true },
                new SystemSettingGroup { Name = "Tax", DisplayOrder = 5, Icon = "bi-percent", Description = "Tax settings", IsActive = true },
                new SystemSettingGroup { Name = "Security", DisplayOrder = 6, Icon = "bi-shield-lock", Description = "Security settings", IsActive = true },
                new SystemSettingGroup { Name = "Localization", DisplayOrder = 7, Icon = "bi-translate", Description = "Language and region settings", IsActive = true }
            };

            foreach (var group in groups)
            {
                await _groupRepository.AddAsync(group);
            }
            await _unitOfWork.SaveChangesAsync();

            // Default settings
            var defaultSettings = new[]
            {
                // General Settings
                new SystemSetting { Key = "SiteName", Value = "DebugOman", Category = "General", GroupName = "General", DataType = "string", DisplayOrder = 1, Description = "Application site name" },
                new SystemSetting { Key = "SiteUrl", Value = "https://localhost:5000", Category = "General", GroupName = "General", DataType = "string", DisplayOrder = 2, Description = "Application base URL" },
                new SystemSetting { Key = "TimeZone", Value = "Arabian Standard Time", Category = "General", GroupName = "General", DataType = "string", DisplayOrder = 3, Description = "System time zone" },
                new SystemSetting { Key = "DateFormat", Value = "yyyy-MM-dd", Category = "General", GroupName = "General", DataType = "string", DisplayOrder = 4, Description = "Date format" },
                new SystemSetting { Key = "ItemsPerPage", Value = "10", Category = "General", GroupName = "General", DataType = "int", DisplayOrder = 5, Description = "Default items per page" },
                
                // Email Settings
                new SystemSetting { Key = "SmtpServer", Value = "smtp.gmail.com", Category = "Email", GroupName = "Email", DataType = "string", DisplayOrder = 1, Description = "SMTP server address" },
                new SystemSetting { Key = "SmtpPort", Value = "587", Category = "Email", GroupName = "Email", DataType = "int", DisplayOrder = 2, Description = "SMTP port" },
                new SystemSetting { Key = "SmtpUser", Value = "", Category = "Email", GroupName = "Email", DataType = "string", DisplayOrder = 3, Description = "SMTP username", IsEncrypted = true },
                new SystemSetting { Key = "SmtpPassword", Value = "", Category = "Email", GroupName = "Email", DataType = "string", DisplayOrder = 4, Description = "SMTP password", IsEncrypted = true },
                new SystemSetting { Key = "FromEmail", Value = "noreply@debugoman.com", Category = "Email", GroupName = "Email", DataType = "string", DisplayOrder = 5, Description = "Default from email address" },
                new SystemSetting { Key = "FromName", Value = "DebugOman", Category = "Email", GroupName = "Email", DataType = "string", DisplayOrder = 6, Description = "Default from name" },
                
                // Payment Settings
                new SystemSetting { Key = "Currency", Value = "USD", Category = "Payment", GroupName = "Payment", DataType = "string", DisplayOrder = 1, Description = "Default currency" },
                new SystemSetting { Key = "CurrencySymbol", Value = "$", Category = "Payment", GroupName = "Payment", DataType = "string", DisplayOrder = 2, Description = "Currency symbol" },
                new SystemSetting { Key = "PaymentMethods", Value = "[\"Cash\",\"CreditCard\",\"BankTransfer\"]", Category = "Payment", GroupName = "Payment", DataType = "json", DisplayOrder = 3, Description = "Available payment methods" },
                
                // Shipping Settings
                new SystemSetting { Key = "FreeShippingThreshold", Value = "100", Category = "Shipping", GroupName = "Shipping", DataType = "decimal", DisplayOrder = 1, Description = "Minimum order amount for free shipping" },
                new SystemSetting { Key = "DefaultShippingCost", Value = "5", Category = "Shipping", GroupName = "Shipping", DataType = "decimal", DisplayOrder = 2, Description = "Default shipping cost" },
                
                // Tax Settings
                new SystemSetting { Key = "TaxRate", Value = "5", Category = "Tax", GroupName = "Tax", DataType = "decimal", DisplayOrder = 1, Description = "Default tax rate percentage" },
                new SystemSetting { Key = "TaxEnabled", Value = "true", Category = "Tax", GroupName = "Tax", DataType = "bool", DisplayOrder = 2, Description = "Enable tax calculation" },
                
                // Security Settings
                new SystemSetting { Key = "MaxLoginAttempts", Value = "5", Category = "Security", GroupName = "Security", DataType = "int", DisplayOrder = 1, Description = "Maximum login attempts before lockout" },
                new SystemSetting { Key = "LockoutMinutes", Value = "15", Category = "Security", GroupName = "Security", DataType = "int", DisplayOrder = 2, Description = "Lockout duration in minutes" },
                new SystemSetting { Key = "SessionTimeout", Value = "20", Category = "Security", GroupName = "Security", DataType = "int", DisplayOrder = 3, Description = "Session timeout in minutes" },
                
                // Localization Settings
                new SystemSetting { Key = "DefaultLanguage", Value = "en", Category = "Localization", GroupName = "Localization", DataType = "string", DisplayOrder = 1, Description = "Default language code" },
                new SystemSetting { Key = "SupportedLanguages", Value = "[\"en\",\"ar\"]", Category = "Localization", GroupName = "Localization", DataType = "json", DisplayOrder = 2, Description = "Supported language codes" }
            };

            foreach (var setting in defaultSettings)
            {
                await _settingRepository.AddAsync(setting);
            }

            await _unitOfWork.SaveChangesAsync();
            await RefreshCacheAsync();
        }
    }
}