using Fitness.Core.Interfaces;
using Fitness.Core.Models;
using System.Globalization;

namespace Fitness.Infrastructure.Repositories
{
    public class MembershipRepository : IMembershipRepository
    {
        private readonly string _path;
        private readonly ILoggerService _logger;

        public MembershipRepository(ILoggerService logger, string? path = null)
        {
            _logger = logger;
            _path = path ?? Path.Combine(AppContext.BaseDirectory, "Data", "Memberships.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            if (!File.Exists(_path))
            {
                File.WriteAllText(_path, "# MembershipID | MemberID | Type | StartDate | EndDate | RemainingVisits | Status" + Environment.NewLine);
            }
        }

        public List<Membership> GetAll()
        {
            var list = new List<Membership>();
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

        public Membership? GetByMemberId(int memberId) =>
            GetAll().LastOrDefault(m => m.MemberId == memberId);

        public Membership? GetById(string membershipId) =>
            GetAll().FirstOrDefault(m => string.Equals(m.MembershipId, membershipId, StringComparison.OrdinalIgnoreCase));

        public void Save(Membership membership)
        {
            var all = GetAll();
            int idx = all.FindIndex(m => string.Equals(m.MembershipId, membership.MembershipId, StringComparison.OrdinalIgnoreCase));
            if (idx >= 0)
                all[idx] = membership;
            else
                all.Add(membership);

            SaveAll(all);
        }

        public string GenerateNextId()
        {
            var all = GetAll();
            int maxNum = 100;
            foreach (var m in all)
            {
                if (m.MembershipId.StartsWith("MS", StringComparison.OrdinalIgnoreCase) &&
                    int.TryParse(m.MembershipId[2..], out int num) && num > maxNum)
                {
                    maxNum = num;
                }
            }
            return $"MS{maxNum + 1}";
        }

        private void SaveAll(List<Membership> items)
        {
            try
            {
                var lines = new List<string>
                {
                    "# MembershipID | MemberID | Type | StartDate | EndDate | RemainingVisits | Status"
                };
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

        private static string Serialize(Membership m)
        {
            string visits = m.RemainingVisits.HasValue ? m.RemainingVisits.Value.ToString() : "Unlimited";
            return string.Join(" | ",
                m.MembershipId,
                m.MemberId,
                m.Type,
                m.StartDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                m.EndDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                visits,
                m.Status);
        }

        private Membership? Deserialize(string line)
        {
            try
            {
                var p = line.Split('|').Select(s => s.Trim()).ToArray();
                if (p.Length < 7)
                {
                    _logger.LogWarning("FileCorruption", $"Malformed membership line: {line}");
                    return null;
                }

                string membershipId = p[0];
                if (!int.TryParse(p[1], out int memberId) ||
                    !DateOnly.TryParseExact(p[3], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly startDate) ||
                    !DateOnly.TryParseExact(p[4], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly endDate))
                {
                    _logger.LogWarning("DateOrIdParseError", $"Invalid date or MemberId in membership line: {line}");
                    return null;
                }

                string type = p[2];
                int? remainingVisits = null;
                if (!string.Equals(p[5], "Unlimited", StringComparison.OrdinalIgnoreCase))
                {
                    if (!int.TryParse(p[5], out int parsedVisits))
                    {
                        _logger.LogWarning("FileCorruption", $"Invalid RemainingVisits in membership line: {line}");
                        return null;
                    }
                    remainingVisits = parsedVisits;
                }

                if (string.Equals(type, "Premium", StringComparison.OrdinalIgnoreCase))
                {
                    return new PremiumMembership(memberId, startDate, endDate) { MembershipId = membershipId };
                }

                var basic = new BasicMembership(memberId, startDate, endDate, remainingVisits ?? 6)
                {
                    MembershipId = membershipId
                };
                basic.RestoreRemainingVisits(remainingVisits);
                return basic;
            }
            catch (Exception ex)
            {
                _logger.LogError("FileParseError", $"Error parsing membership line: {line}", ex);
                return null;
            }
        }
    }
}
