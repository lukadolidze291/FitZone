using Fitness.Core.Interfaces;

namespace Fitness.Infrastructure.Logging
{
    public class FileLoggerService : ILoggerService
    {
        private readonly string _logPath;

        public FileLoggerService(string? logPath = null)
        {
            _logPath = logPath ?? Path.Combine(AppContext.BaseDirectory, "Data", "ActivityLog.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(_logPath)!);
            if (!File.Exists(_logPath))
            {
                File.WriteAllText(_logPath, string.Empty);
            }
        }

        public void LogInfo(string action, string details) => WriteEntry("INFO", action, details);

        public void LogWarning(string action, string details) => WriteEntry("WARN", action, details);

        public void LogError(string action, string details, Exception? ex = null)
        {
            string fullDetails = ex == null ? details : $"{details} | Exception: {ex.GetType().Name}: {ex.Message}";
            WriteEntry("ERROR", action, fullDetails);
        }

        public List<string> GetRecentLogs(int count = 50)
        {
            try
            {
                if (!File.Exists(_logPath)) return new List<string>();
                return File.ReadAllLines(_logPath)
                    .Where(l => !string.IsNullOrWhiteSpace(l))
                    .TakeLast(count)
                    .ToList();
            }
            catch
            {
                return new List<string>();
            }
        }

        private void WriteEntry(string level, string action, string details)
        {
            try
            {
                string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | {level,-5} | {action} | {details}";
                File.AppendAllLines(_logPath, new[] { line });
            }
            catch
            {
                // Avoid crashing the application if logging itself encounters an I/O issue.
            }
        }
    }
}
