using Fitness.Core.Interfaces;
using Fitness.Core.Models;
using System.Globalization;

namespace Fitness.Infrastructure.Repositories
{
    public class WorkoutSessionRepository : IWorkoutSessionRepository
    {
        private readonly string _path;
        private readonly ILoggerService _logger;

        public WorkoutSessionRepository(ILoggerService logger, string? path = null)
        {
            _logger = logger;
            _path = path ?? Path.Combine(AppContext.BaseDirectory, "Data", "WorkoutSessions.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            if (!File.Exists(_path))
            {
                File.WriteAllLines(_path, new[]
                {
                    "# SessionID | TrainerID | Type | StartDateTime | DurationMinutes | Capacity | IsCancelled | MemberIds"
                });
            }
        }

        public List<WorkoutSession> GetAll()
        {
            var list = new List<WorkoutSession>();
            try
            {
                foreach (var line in File.ReadAllLines(_path))
                {
                    if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith('#')) continue;
                    var item = Deserialize(line);
                    if (item != null) list.Add(item);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError("FileReadError", $"Failed reading {_path}", ex);
            }
            return list;
        }

        public WorkoutSession? GetById(string sessionId) =>
            GetAll().FirstOrDefault(s => string.Equals(s.SessionId, sessionId, StringComparison.OrdinalIgnoreCase));

        public void Add(WorkoutSession session)
        {
            var all = GetAll();
            all.Add(session);
            SaveAll(all);
        }

        public void Update(WorkoutSession session)
        {
            var all = GetAll();
            int idx = all.FindIndex(s => string.Equals(s.SessionId, session.SessionId, StringComparison.OrdinalIgnoreCase));
            if (idx >= 0)
            {
                all[idx] = session;
                SaveAll(all);
            }
        }

        public string GenerateNextId()
        {
            var all = GetAll();
            int maxNum = 100;
            foreach (var s in all)
            {
                if (s.SessionId.StartsWith("WS", StringComparison.OrdinalIgnoreCase) &&
                    int.TryParse(s.SessionId[2..], out int num) && num > maxNum)
                {
                    maxNum = num;
                }
            }
            return $"WS{maxNum + 1}";
        }

        private void SaveAll(List<WorkoutSession> sessions)
        {
            try
            {
                var lines = new List<string>
                {
                    "# SessionID | TrainerID | Type | StartDateTime | DurationMinutes | Capacity | IsCancelled | MemberIds"
                };
                lines.AddRange(sessions.Select(Serialize));
                string tempPath = _path + ".tmp";
                File.WriteAllLines(tempPath, lines);
                File.Move(tempPath, _path, overwrite: true);
            }
            catch (Exception ex)
            {
                _logger.LogError("FileWriteError", $"Failed saving {_path}", ex);
                throw;
            }
        }

        private static string Serialize(WorkoutSession s)
        {
            string members = s.MemberIds.Count == 0 ? "-" : string.Join(",", s.MemberIds);
            return string.Join(" | ",
                s.SessionId,
                $"T{s.TrainerId:D2}",
                s.WorkoutType,
                s.StartDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                s.DurationMinutes,
                s.Capacity,
                s.IsCancelled,
                members);
        }

        private WorkoutSession? Deserialize(string line)
        {
            try
            {
                var p = line.Split('|').Select(s => s.Trim()).ToArray();
                if (p.Length < 7)
                {
                    _logger.LogWarning("FileCorruption", $"Malformed workout session line: {line}");
                    return null;
                }

                string rawTrainerId = p[1].StartsWith("T", StringComparison.OrdinalIgnoreCase) ? p[1][1..] : p[1];
                if (!int.TryParse(rawTrainerId, out int trainerId) ||
                    !DateTime.TryParseExact(p[3], "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime startDateTime) ||
                    !int.TryParse(p[4], out int duration) ||
                    !int.TryParse(p[5], out int capacity))
                {
                    _logger.LogWarning("DateOrNumberParseError", $"Invalid data in workout session line: {line}");
                    return null;
                }

                bool isCancelled = bool.TryParse(p[6], out bool cancelled) && cancelled;
                var memberIds = new List<int>();
                if (p.Length >= 8 && p[7] != "-" && !string.IsNullOrWhiteSpace(p[7]))
                {
                    foreach (var rawId in p[7].Split(',', StringSplitOptions.RemoveEmptyEntries))
                    {
                        if (int.TryParse(rawId.Trim(), out int mId)) memberIds.Add(mId);
                    }
                }

                var session = new WorkoutSession
                {
                    SessionId = p[0],
                    TrainerId = trainerId,
                    WorkoutType = p[2],
                    StartDateTime = startDateTime,
                    DurationMinutes = duration,
                    Capacity = capacity
                };
                session.RestoreState(isCancelled, memberIds);
                return session;
            }
            catch (Exception ex)
            {
                _logger.LogError("FileParseError", $"Error parsing workout session line: {line}", ex);
                return null;
            }
        }
    }
}
