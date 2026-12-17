using Fitness.Core.Interfaces;
using Fitness.Core.Models;
using System.Globalization;

namespace Fitness.Infrastructure.Repositories
{
    public class BookingRepository : IBookingRepository
    {
        private readonly string _path;
        private readonly ILoggerService _logger;

        public BookingRepository(ILoggerService logger, string? path = null)
        {
            _logger = logger;
            _path = path ?? Path.Combine(AppContext.BaseDirectory, "Data", "Bookings.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            if (!File.Exists(_path))
            {
                File.WriteAllLines(_path, new[]
                {
                    "# BookingID | MemberID | SessionID | BookedAt | Status"
                });
            }
        }

        public List<Booking> GetAll()
        {
            var list = new List<Booking>();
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

        public Booking? GetById(string bookingId) =>
            GetAll().FirstOrDefault(b => string.Equals(b.BookingId, bookingId, StringComparison.OrdinalIgnoreCase));

        public void Add(Booking booking)
        {
            var all = GetAll();
            all.Add(booking);
            SaveAll(all);
        }

        public void Update(Booking booking)
        {
            var all = GetAll();
            int idx = all.FindIndex(b => string.Equals(b.BookingId, booking.BookingId, StringComparison.OrdinalIgnoreCase));
            if (idx >= 0)
            {
                all[idx] = booking;
                SaveAll(all);
            }
        }

        public string GenerateNextId()
        {
            var all = GetAll();
            int maxNum = 1000;
            foreach (var b in all)
            {
                if (b.BookingId.StartsWith("BK", StringComparison.OrdinalIgnoreCase) &&
                    int.TryParse(b.BookingId[2..], out int num) && num > maxNum)
                {
                    maxNum = num;
                }
            }
            return $"BK{maxNum + 1}";
        }

        private void SaveAll(List<Booking> items)
        {
            try
            {
                var lines = new List<string> { "# BookingID | MemberID | SessionID | BookedAt | Status" };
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

        private static string Serialize(Booking b) =>
            string.Join(" | ",
                b.BookingId,
                b.MemberId,
                b.SessionId,
                b.BookedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                b.Status);

        private Booking? Deserialize(string line)
        {
            try
            {
                var p = line.Split('|').Select(s => s.Trim()).ToArray();
                if (p.Length < 5 ||
                    !int.TryParse(p[1], out int memberId) ||
                    !DateTime.TryParseExact(p[3], "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime bookedAt) ||
                    !Enum.TryParse(p[4], out BookingStatus status))
                {
                    _logger.LogWarning("FileCorruption", $"Malformed booking line: {line}");
                    return null;
                }

                return new Booking
                {
                    BookingId = p[0],
                    MemberId = memberId,
                    SessionId = p[2],
                    BookedAt = bookedAt,
                    Status = status
                };
            }
            catch (Exception ex)
            {
                _logger.LogError("FileParseError", $"Error parsing booking line: {line}", ex);
                return null;
            }
        }
    }
}
