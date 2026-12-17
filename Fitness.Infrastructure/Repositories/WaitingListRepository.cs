using Fitness.Core.Interfaces;
using Fitness.Core.Models;
using System.Globalization;

namespace Fitness.Infrastructure.Repositories
{
    public class WaitingListRepository : IWaitingListRepository
    {
        private readonly string _path;
        private readonly ILoggerService _logger;

        public WaitingListRepository(ILoggerService logger, string? path = null)
        {
            _logger = logger;
            _path = path ?? Path.Combine(AppContext.BaseDirectory, "Data", "WaitingList.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            if (!File.Exists(_path))
            {
                File.WriteAllLines(_path, new[]
                {
                    "# EntryID | MemberID | SessionID | CreatedAt"
                });
            }
        }

        public List<WaitingListEntry> GetAll()
        {
            var list = new List<WaitingListEntry>();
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

        public void Add(WaitingListEntry entry)
        {
            var all = GetAll();
            all.Add(entry);
            SaveAll(all);
        }

        public void Remove(string entryId)
        {
            var all = GetAll();
            all.RemoveAll(e => string.Equals(e.EntryId, entryId, StringComparison.OrdinalIgnoreCase));
            SaveAll(all);
        }

        public string GenerateNextId()
        {
            var all = GetAll();
            int maxNum = 100;
            foreach (var w in all)
            {
                if (w.EntryId.StartsWith("WL", StringComparison.OrdinalIgnoreCase) &&
                    int.TryParse(w.EntryId[2..], out int num) && num > maxNum)
                {
                    maxNum = num;
                }
            }
            return $"WL{maxNum + 1}";
        }

        private void SaveAll(List<WaitingListEntry> items)
        {
            try
            {
                var lines = new List<string> { "# EntryID | MemberID | SessionID | CreatedAt" };
                lines.AddRange(items.Select(Serialize));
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

        private static string Serialize(WaitingListEntry w) =>
            string.Join(" | ",
                w.EntryId,
                w.MemberId,
                w.SessionId,
                w.CreatedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));

        private WaitingListEntry? Deserialize(string line)
        {
            try
            {
                var p = line.Split('|').Select(s => s.Trim()).ToArray();
                if (p.Length < 4 ||
                    !int.TryParse(p[1], out int memberId) ||
                    !DateTime.TryParseExact(p[3], "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime createdAt))
                {
                    _logger.LogWarning("FileCorruption", $"Malformed waiting list line: {line}");
                    return null;
                }

                return new WaitingListEntry
                {
                    EntryId = p[0],
                    MemberId = memberId,
                    SessionId = p[2],
                    CreatedAt = createdAt
                };
            }
            catch (Exception ex)
            {
                _logger.LogError("FileParseError", $"Error parsing waiting list line: {line}", ex);
                return null;
            }
        }
    }
}
