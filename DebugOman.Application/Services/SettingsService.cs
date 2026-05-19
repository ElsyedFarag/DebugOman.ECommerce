using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace DebugOman.Application.Services
{
    public class SettingsService : ISettingsService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMemoryCache _cache;
        private readonly ILogger<SettingsService> _logger;
        private readonly SemaphoreSlim _semaphore = new(1, 1);
        private const string SettingsCacheKey = "SiteSettings";

        private static readonly MemoryCacheEntryOptions CacheOptions = new()
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30),
            SlidingExpiration = TimeSpan.FromMinutes(10)
        };

        private static readonly JsonSerializerOptions JsonWriteOptions = new()
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        private static readonly JsonSerializerOptions JsonReadOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        // Properties that should never be updated via reflection
        private static readonly HashSet<string> ExcludedProperties =
            new(StringComparer.OrdinalIgnoreCase) { "Id", "CreatedAt" };

        public SettingsService(
            IUnitOfWork unitOfWork,
            IMemoryCache cache,
            ILogger<SettingsService> logger)
        {
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
            _cache = cache ?? throw new ArgumentNullException(nameof(cache));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        // ──────────────────────────────────────────────
        // GET
        // ──────────────────────────────────────────────

        /// <summary>
        /// Returns settings from cache if available; otherwise loads from the database.
        /// </summary>
        public async Task<SiteSettings> GetSettingsAsync()
        {
            if (_cache.TryGetValue(SettingsCacheKey, out SiteSettings? cached) && cached is not null)
                return cached;

            await _semaphore.WaitAsync();
            try
            {
                // Double-check after acquiring the lock
                if (_cache.TryGetValue(SettingsCacheKey, out cached) && cached is not null)
                    return cached;

                var settings = await _unitOfWork.Repository<SiteSettings>()
                                               .Query()
                                               .FirstOrDefaultAsync()
                               ?? new SiteSettings();

                _cache.Set(SettingsCacheKey, settings, CacheOptions);
                return settings;
            }
            finally
            {
                _semaphore.Release();
            }
        }

        /// <summary>
        /// Synchronous overload — use only when async context is unavailable.
        /// Prefer <see cref="GetSettingsAsync"/> in all other cases.
        /// </summary>
        public SiteSettings GetSettings() =>
            GetSettingsAsync().GetAwaiter().GetResult();

        // ──────────────────────────────────────────────
        // UPDATE
        // ──────────────────────────────────────────────

        public async Task<SiteSettings> UpdateSettingsAsync(SiteSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);

            var existing = await GetSettingsAsync();

            try
            {
                SiteSettings persisted;

                if (existing.Id == 0)
                {
                    // First-time insert
                    settings.CreatedAt = DateTime.UtcNow;
                    settings.LastUpdated = DateTime.UtcNow;
                    await _unitOfWork.Repository<SiteSettings>().AddAsync(settings);
                    await _unitOfWork.SaveChangesAsync();

                    // After SaveChanges the EF-generated Id is populated on `settings`
                    persisted = settings;
                }
                else
                {
                    // Partial update — only writable, non-excluded properties
                    foreach (var prop in GetEditableProperties())
                    {
                        prop.SetValue(existing, prop.GetValue(settings));
                    }

                    existing.LastUpdated = DateTime.UtcNow;
                    _unitOfWork.Repository<SiteSettings>().Update(existing);
                    await _unitOfWork.SaveChangesAsync();
                    persisted = existing;
                }

                _cache.Set(SettingsCacheKey, persisted, CacheOptions);
                _logger.LogInformation("Settings updated successfully (Id={Id})", persisted.Id);
                return persisted;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating settings");
                throw;
            }
        }

        public async Task<bool> UpdateSettingAsync(string settingName, object value)
        {
            if (string.IsNullOrWhiteSpace(settingName))
                return false;

            var prop = GetProperty(settingName);
            if (prop is null || !prop.CanWrite)
                return false;

            try
            {
                var settings = await GetSettingsAsync();
                prop.SetValue(settings, Convert.ChangeType(value, prop.PropertyType));
                await UpdateSettingsAsync(settings);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating setting '{SettingName}'", settingName);
                return false;
            }
        }

        // ──────────────────────────────────────────────
        // READ SINGLE / ALL
        // ──────────────────────────────────────────────

        public async Task<T?> GetSettingValueAsync<T>(string settingName, T? defaultValue = default)
        {
            if (string.IsNullOrWhiteSpace(settingName))
                return defaultValue;

            var prop = GetProperty(settingName);
            if (prop is null || !prop.CanRead)
                return defaultValue;

            try
            {
                var settings = await GetSettingsAsync();
                var raw = prop.GetValue(settings);
                return raw is null ? defaultValue : (T)Convert.ChangeType(raw, typeof(T));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error reading setting '{SettingName}'", settingName);
                return defaultValue;
            }
        }

        public async Task<Dictionary<string, object>> GetAllSettingsAsync()
        {
            var settings = await GetSettingsAsync();

            return typeof(SiteSettings)
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanRead)
                .Select(p => (p.Name, Value: p.GetValue(settings)))
                .Where(x => x.Value is not null)
                .ToDictionary(x => x.Name, x => x.Value!);
        }

        // ──────────────────────────────────────────────
        // RESET / CACHE
        // ──────────────────────────────────────────────

        public async Task<bool> ResetToDefaultAsync()
        {
            try
            {
                await UpdateSettingsAsync(new SiteSettings());
                _logger.LogInformation("Settings reset to defaults");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error resetting settings to default");
                return false;
            }
        }

        public void ClearCache() => _cache.Remove(SettingsCacheKey);

        // ──────────────────────────────────────────────
        // VALIDATION
        // ──────────────────────────────────────────────

        public async Task<bool> ValidateSettingsAsync(SiteSettings settings)
        {
            if (settings is null)
                return false;

            var results = new List<ValidationResult>();
            bool isValid = Validator.TryValidateObject(
                settings, new ValidationContext(settings), results, validateAllProperties: true);

            if (!isValid)
            {
                foreach (var r in results)
                    _logger.LogWarning("Validation failed: {Error}", r.ErrorMessage);
                return false;
            }

            if (settings.EnableFreeShipping && settings.FreeShippingMinimumAmount <= 0)
            {
                _logger.LogWarning("Free shipping is enabled but the minimum amount is not set or zero");
                return false;
            }

            if (settings.EnableTax && settings.DefaultTaxRate is < 0 or > 100)
            {
                _logger.LogWarning("Invalid tax rate: {Rate}", settings.DefaultTaxRate);
                return false;
            }

            if (settings.ProductsPerPage is < 1 or > 100)
            {
                _logger.LogWarning("Invalid products per page: {Value}", settings.ProductsPerPage);
                return false;
            }

            if (settings.MaxImageSizeMB is < 1 or > 20)
            {
                _logger.LogWarning("Invalid max image size (MB): {Value}", settings.MaxImageSizeMB);
                return false;
            }

            return await Task.FromResult(true);
        }

        // ──────────────────────────────────────────────
        // IMPORT / EXPORT / BACKUP / RESTORE
        // ──────────────────────────────────────────────

        public async Task<string> ExportSettingsAsJsonAsync()
        {
            var settings = await GetSettingsAsync();
            return JsonSerializer.Serialize(settings, JsonWriteOptions);
        }

        public async Task<bool> ImportSettingsFromJsonAsync(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return false;

            try
            {
                var settings = JsonSerializer.Deserialize<SiteSettings>(json, JsonReadOptions);
                if (settings is not null && await ValidateSettingsAsync(settings))
                {
                    await UpdateSettingsAsync(settings);
                    return true;
                }
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Invalid JSON format during settings import");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during settings import");
            }

            return false;
        }

        public async Task<bool> BackupSettingsAsync(string backupPath)
        {
            if (!IsValidFilePath(backupPath))
            {
                _logger.LogWarning("Invalid backup path: {Path}", backupPath);
                return false;
            }

            try
            {
                var json = await ExportSettingsAsJsonAsync();

                var directory = Path.GetDirectoryName(backupPath);
                if (!string.IsNullOrEmpty(directory))
                    Directory.CreateDirectory(directory);

                await File.WriteAllTextAsync(backupPath, json);
                _logger.LogInformation("Settings backed up to {Path}", backupPath);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error backing up settings to {Path}", backupPath);
                return false;
            }
        }

        public async Task<bool> RestoreSettingsFromBackupAsync(string backupPath)
        {
            if (!IsValidFilePath(backupPath))
            {
                _logger.LogWarning("Invalid restore path: {Path}", backupPath);
                return false;
            }

            if (!File.Exists(backupPath))
            {
                _logger.LogWarning("Backup file not found: {Path}", backupPath);
                return false;
            }

            try
            {
                var json = await File.ReadAllTextAsync(backupPath);
                return await ImportSettingsFromJsonAsync(json);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error restoring settings from {Path}", backupPath);
                return false;
            }
        }

        // ──────────────────────────────────────────────
        // PRIVATE HELPERS
        // ──────────────────────────────────────────────

        private static PropertyInfo? GetProperty(string name) =>
            typeof(SiteSettings).GetProperty(name,
                BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance);

        private static IEnumerable<PropertyInfo> GetEditableProperties() =>
            typeof(SiteSettings)
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanWrite && !ExcludedProperties.Contains(p.Name));

        private static bool IsValidFilePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return false;

            try
            {
                var fullPath = Path.GetFullPath(path);
                return !string.IsNullOrEmpty(Path.GetFileName(fullPath));
            }
            catch
            {
                return false;
            }
        }
    }
}