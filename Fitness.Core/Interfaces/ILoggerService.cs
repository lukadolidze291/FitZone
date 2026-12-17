namespace Fitness.Core.Interfaces
{
    public interface ILoggerService
    {
        void LogInfo(string action, string details);
        void LogWarning(string action, string details);
        void LogError(string action, string details, Exception? ex = null);
        List<string> GetRecentLogs(int count = 50);
    }
}
