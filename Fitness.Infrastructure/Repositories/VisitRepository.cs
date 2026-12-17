using Fitness.Core.Interfaces;
using Fitness.Core.Models;
using System.Globalization;

namespace Fitness.Infrastructure.Repositories
{
    public class VisitRepository : IVisitRepository
    {
        private readonly string _path;
        private readonly ILoggerService _logger;

        public VisitRepository(ILoggerService logger, string? path = null)
        {
            _logger = logger;
            _path = path ?? Path.Combine(AppContext.BaseDirectory, "Data", "Visits.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            if (!File.Exists(_path))
            {
                File.WriteAllLines(_path, new[]
                {
                    "# VisitID | MemberID | VisitedAt"
                });
            }
        }

        public List<Visit> GetAll()
        {
            var list = new List<Visit>();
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

        public void Add(Visit visit)
        {
            var all = GetAll();
            all.Add(visit);
            try
            {
                var lines = new List<string> { "# VisitID | MemberID | VisitedAt" };
                lines.AddRange(all.Select(Serialize));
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

        public string GenerateNextId()
        {
            var all = GetAll();
            int maxNum = 1000;
            foreach (var v in all)
            {
                if (v.VisitId.StartsWith("VS", StringComparison.OrdinalIgnoreCase) &&
                    int.TryParse(v.VisitId[2..], out int num) && num > maxNum)
                {
                    maxNum = num;
                }
            }
            return $"VS{maxNum + 1}";
        }

        private static string Serialize(Visit v) =>
            string.Join(" | ",
                v.VisitId,
                v.MemberId,
                v.VisitedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));

        private Visit? Deserialize(string line)
        {
            try
            {
                var p = line.Split('|').Select(s => s.Trim()).ToArray();
                if (p.Length < 3 ||
                    !int.TryParse(p[1], out int memberId) ||
                    !DateTime.TryParseExact(p[2], "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime visitedAt))
                {
                    _logger.LogWarning("FileCorruption", $"Malformed visit line: {line}");
                    return null;
                }

                return new Visit
                {
                    VisitId = p[0],
                    MemberId = memberId,
                    VisitedAt = visitedAt
                };
            }
            catch (Exception ex)
            {
                _logger.LogError("FileParseError", $"Error parsing visit line: {line}", ex);
                return null;
            }
        }
    }
}
