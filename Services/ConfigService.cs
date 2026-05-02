using System;
using System.IO;
using System.Text.Json;
using System.Threading;

namespace MarkdownEditor.Services
{
    /// <summary>
    /// Application configuration settings
    /// </summary>
    public class AppSettings
    {
        public Language Language { get; set; } = Language.English;
        public string Theme { get; set; } = "light";
        public int WindowWidth { get; set; } = 1200;
        public int WindowHeight { get; set; } = 800;
        public bool WindowMaximized { get; set; } = false;
        public double SplitterRatio { get; set; } = 0.5; // Ratio of splitter position (0-1)
        public List<string> RecentFiles { get; set; } = new();
        public bool AutoSave { get; set; } = false;
    }

    /// <summary>
    /// Service for managing application configuration with debounced save
    /// </summary>
    public class ConfigService : IDisposable
    {
        private static readonly string ConfigFileName = "config.json";
        private readonly string _configPath;
        private AppSettings _settings;
        private System.Threading.Timer? _saveTimer;
        private bool _pendingSave;
        private readonly object _saveLock = new();
        private const int SaveDebounceMs = 500; // Debounce interval for saves
        private static readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };

        public AppSettings Settings => _settings;

        public ConfigService()
        {
            // Store config in user's AppData folder
            string appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string appFolder = Path.Combine(appDataPath, "MarkdownEditor");
            
            if (!Directory.Exists(appFolder))
            {
                Directory.CreateDirectory(appFolder);
            }
            
            _configPath = Path.Combine(appFolder, ConfigFileName);
            _settings = Load();
        }

        /// <summary>
        /// Loads settings from the config file
        /// </summary>
        private AppSettings Load()
        {
            if (!File.Exists(_configPath))
            {
                return new AppSettings();
            }

            try
            {
                string json = File.ReadAllText(_configPath);
                var settings = JsonSerializer.Deserialize<AppSettings>(json);
                return settings ?? new AppSettings();
            }
            catch
            {
                // If config is corrupted, return defaults
                return new AppSettings();
            }
        }

        /// <summary>
        /// Saves settings to the config file with debouncing
        /// </summary>
        public void Save()
        {
            lock (_saveLock)
            {
                _pendingSave = true;
                _saveTimer?.Dispose();
                _saveTimer = new System.Threading.Timer(SaveCallback, null, SaveDebounceMs, Timeout.Infinite);
            }
        }

        private void SaveCallback(object? state)
        {
            lock (_saveLock)
            {
                if (!_pendingSave) return;
                _pendingSave = false;
            }
            
            SaveImmediate();
        }

        /// <summary>
        /// Saves settings immediately without debouncing
        /// </summary>
        public void SaveImmediate()
        {
            try
            {
                string json = JsonSerializer.Serialize(_settings, _jsonOptions);
                File.WriteAllText(_configPath, json);
            }
            catch
            {
                // Ignore save errors
            }
        }

        public void Dispose()
        {
            _saveTimer?.Dispose();
            // Ensure pending changes are saved on dispose
            if (_pendingSave)
            {
                SaveImmediate();
            }
        }

        /// <summary>
        /// Updates and saves the language setting
        /// </summary>
        public void SetLanguage(Language language)
        {
            _settings.Language = language;
            Save();
        }

        /// <summary>
        /// Updates and saves the theme setting
        /// </summary>
        public void SetTheme(string theme)
        {
            _settings.Theme = theme;
            Save();
        }

        /// <summary>
        /// Updates and saves window size settings
        /// </summary>
        public void SetWindowSize(int width, int height, bool maximized)
        {
            _settings.WindowWidth = width;
            _settings.WindowHeight = height;
            _settings.WindowMaximized = maximized;
            Save();
        }

        /// <summary>
        /// Updates and saves recent files list
        /// </summary>
        public void SetRecentFiles(List<string> recentFiles)
        {
            _settings.RecentFiles = recentFiles;
            Save();
        }

        /// <summary>
        /// Updates and saves splitter ratio
        /// </summary>
        public void SetSplitterRatio(double ratio)
        {
            _settings.SplitterRatio = Math.Max(0.1, Math.Min(0.9, ratio));
            Save();
        }

        /// <summary>
        /// Updates and saves auto-save setting
        /// </summary>
        public void SetAutoSave(bool enabled)
        {
            _settings.AutoSave = enabled;
            Save();
        }
    }
}
