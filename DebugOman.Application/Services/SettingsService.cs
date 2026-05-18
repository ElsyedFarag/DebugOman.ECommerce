using System.Text.Json;
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DebugOman.Application.Services
{
    public class SettingsService : ISettingsService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IQueryable<SiteSettings> _settings;
        private SiteSettings _cachedSettings;
        private readonly object _lockObject = new object();

        public SettingsService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
            _settings = _unitOfWork.Repository<SiteSettings>().Query();
        }

        public SiteSettings GetSettings()
        {
            if (_cachedSettings == null)
            {
                lock (_lockObject)
                {
                    if (_cachedSettings == null)
                    {
                        _cachedSettings = _settings.FirstOrDefault() ?? new SiteSettings();
                    }
                }
            }
            return _cachedSettings;
        }

        public async Task<SiteSettings> UpdateSettingsAsync(SiteSettings settings)
        {
            var existingSettings = GetSettings();

            if (existingSettings.Id == 0)
            {
                settings.CreatedAt = DateTime.UtcNow;
                await _unitOfWork.Repository<SiteSettings>().AddAsync(settings);
            }
            else
            {
                var properties = typeof(SiteSettings).GetProperties();
                foreach (var prop in properties)
                {
                    if (prop.Name != "Id" && prop.Name != "CreatedAt")
                    {
                        var newValue = prop.GetValue(settings);
                        prop.SetValue(existingSettings, newValue);
                    }
                }
                existingSettings.LastUpdated = DateTime.UtcNow;
                _unitOfWork.Repository<SiteSettings>().Update(existingSettings);
            }

            await _unitOfWork.SaveChangesAsync();

            // تحديث الكاش
            lock (_lockObject)
            {
                _cachedSettings = existingSettings.Id == 0 ? settings : existingSettings;
            }

            return _cachedSettings;
        }

        public async Task<T> GetSettingValueAsync<T>(string settingName, T defaultValue = default)
        {
            var settings = GetSettings();
            var property = typeof(SiteSettings).GetProperty(settingName);

            if (property != null)
            {
                var value = property.GetValue(settings);
                if (value != null)
                {
                    return (T)value;
                }
            }

            return defaultValue;
        }

        public async Task<bool> UpdateSettingAsync(string settingName, object value)
        {
            var settings = GetSettings();
            var property = typeof(SiteSettings).GetProperty(settingName);

            if (property != null && property.CanWrite)
            {
                property.SetValue(settings, value);
                await UpdateSettingsAsync(settings);
                return true;
            }

            return false;
        }

        public async Task<Dictionary<string, object>> GetAllSettingsAsync()
        {
            var settings = GetSettings();
            var settingsDict = new Dictionary<string, object>();
            var properties = typeof(SiteSettings).GetProperties();

            foreach (var prop in properties)
            {
                var value = prop.GetValue(settings);
                if (value != null)
                {
                    settingsDict[prop.Name] = value;
                }
            }

            return settingsDict;
        }

        public async Task<bool> ResetToDefaultAsync()
        {
            var defaultSettings = new SiteSettings();
            await UpdateSettingsAsync(defaultSettings);
            return true;
        }

        public async Task<bool> BackupSettingsAsync(string backupPath)
        {
            try
            {
                var settings = GetSettings();
                var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions
                {
                    WriteIndented = true
                });

                await File.WriteAllTextAsync(backupPath, json);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> RestoreSettingsFromBackupAsync(string backupPath)
        {
            try
            {
                var json = await File.ReadAllTextAsync(backupPath);
                var settings = JsonSerializer.Deserialize<SiteSettings>(json);

                if (settings != null)
                {
                    await UpdateSettingsAsync(settings);
                    return true;
                }
            }
            catch
            {
                return false;
            }

            return false;
        }

        public async Task<bool> ValidateSettingsAsync(SiteSettings settings)
        {
            var validationResults = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
            var context = new System.ComponentModel.DataAnnotations.ValidationContext(settings);

            bool isValid = System.ComponentModel.DataAnnotations.Validator.TryValidateObject(
                settings, context, validationResults, true);

            // تحقق إضافي مخصص
            if (settings.EnableFreeShipping && settings.FreeShippingMinimumAmount <= 0)
            {
                return false;
            }

            if (settings.EnableTax && (settings.DefaultTaxRate < 0 || settings.DefaultTaxRate > 100))
            {
                return false;
            }

            return isValid;
        }

        public async Task<string> ExportSettingsAsJsonAsync()
        {
            var settings = GetSettings();
            return JsonSerializer.Serialize(settings, new JsonSerializerOptions
            {
                WriteIndented = true
            });
        }

        public async Task<bool> ImportSettingsFromJsonAsync(string json)
        {
            try
            {
                var settings = JsonSerializer.Deserialize<SiteSettings>(json);
                if (settings != null && await ValidateSettingsAsync(settings))
                {
                    await UpdateSettingsAsync(settings);
                    return true;
                }
            }
            catch
            {
                return false;
            }

            return false;
        }
    }
}