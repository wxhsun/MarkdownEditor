using System.Text;

namespace MarkdownEditor.Services
{
    /// <summary>
    /// Result of a file operation
    /// </summary>
    public class FileOperationResult
    {
        public bool Success { get; }
        public string ErrorMessage { get; }
        public string FilePath { get; }
        public string Content { get; }

        public static FileOperationResult SuccessResult(string? filePath = null, string? content = null)
            => new FileOperationResult(true, null, filePath, content);

        public static FileOperationResult Error(string message)
            => new FileOperationResult(false, message, null, null);

        public static FileOperationResult Cancelled
            => new FileOperationResult(false, "Operation cancelled", null, null);

        private FileOperationResult(bool success, string? errorMessage, string? filePath, string? content)
        {
            Success = success;
            ErrorMessage = errorMessage ?? string.Empty;
            FilePath = filePath ?? string.Empty;
            Content = content ?? string.Empty;
        }
    }

    /// <summary>
    /// Service for managing file operations
    /// </summary>
    public class FileManager
    {
        public string CurrentFilePath { get; private set; } = string.Empty;
        public string CurrentFileName { get; private set; } = "Untitled.md";
        public bool IsModified { get; private set; }
        public Encoding CurrentEncoding { get; private set; } = Encoding.UTF8;

        private readonly List<string> _recentFiles = new();
        private const int MaxRecentFiles = 10;

        /// <summary>
        /// Creates a new file
        /// </summary>
        public FileOperationResult CreateNewFile()
        {
            CurrentFilePath = string.Empty;
            CurrentFileName = "Untitled.md";
            IsModified = false;
            CurrentEncoding = Encoding.UTF8;
            return FileOperationResult.SuccessResult();
        }

        /// <summary>
        /// Opens a file from the specified path
        /// </summary>
        public FileOperationResult OpenFile(string filePath)
        {
            try
            {
                if (!File.Exists(filePath))
                {
                    return FileOperationResult.Error($"File not found: {filePath}");
                }

                string content = File.ReadAllText(filePath, Encoding.UTF8);
                CurrentFilePath = filePath;
                CurrentFileName = Path.GetFileName(filePath);
                CurrentEncoding = Encoding.UTF8;
                IsModified = false;

                AddToRecentFiles(filePath);
                return FileOperationResult.SuccessResult(filePath, content);
            }
            catch (Exception ex)
            {
                return FileOperationResult.Error($"Failed to open file: {ex.Message}");
            }
        }

        /// <summary>
        /// Saves content to the current file path
        /// </summary>
        public FileOperationResult SaveFile(string content)
        {
            if (string.IsNullOrEmpty(CurrentFilePath))
            {
                return FileOperationResult.Error("No file path specified. Use SaveAs instead.");
            }

            try
            {
                File.WriteAllText(CurrentFilePath, content, CurrentEncoding);
                IsModified = false;
                AddToRecentFiles(CurrentFilePath);
                return FileOperationResult.SuccessResult(CurrentFilePath);
            }
            catch (Exception ex)
            {
                return FileOperationResult.Error($"Failed to save file: {ex.Message}");
            }
        }

        /// <summary>
        /// Saves content to a new file path
        /// </summary>
        public FileOperationResult SaveFileAs(string content, string filePath)
        {
            try
            {
                // Ensure .md extension
                if (!filePath.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
                {
                    filePath += ".md";
                }

                File.WriteAllText(filePath, content, Encoding.UTF8);
                CurrentFilePath = filePath;
                CurrentFileName = Path.GetFileName(filePath);
                CurrentEncoding = Encoding.UTF8;
                IsModified = false;

                AddToRecentFiles(filePath);
                return FileOperationResult.SuccessResult(filePath);
            }
            catch (Exception ex)
            {
                return FileOperationResult.Error($"Failed to save file: {ex.Message}");
            }
        }

        /// <summary>
        /// Gets the list of recent files
        /// </summary>
        public List<string> GetRecentFiles()
        {
            // Filter out files that no longer exist
            _recentFiles.RemoveAll(f => !File.Exists(f));
            return new List<string>(_recentFiles);
        }

        /// <summary>
        /// Clears the recent files list
        /// </summary>
        public void ClearRecentFiles()
        {
            _recentFiles.Clear();
        }

        /// <summary>
        /// Loads recent files from a saved list (e.g., from config)
        /// </summary>
        public void LoadRecentFiles(List<string> recentFiles)
        {
            _recentFiles.Clear();
            foreach (var file in recentFiles)
            {
                if (File.Exists(file))
                {
                    _recentFiles.Add(file);
                }
            }
        }

        private void AddToRecentFiles(string filePath)
        {
            // Remove if already exists
            _recentFiles.RemoveAll(f => f.Equals(filePath, StringComparison.OrdinalIgnoreCase));

            // Add to beginning
            _recentFiles.Insert(0, filePath);

            // Trim to max size
            while (_recentFiles.Count > MaxRecentFiles)
            {
                _recentFiles.RemoveAt(_recentFiles.Count - 1);
            }
        }
    }
}
