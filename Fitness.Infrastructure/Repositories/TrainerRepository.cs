using Fitness.Core.Interfaces;
using Fitness.Core.Models;

namespace Fitness.Infrastructure.Repositories
{
    public class TrainerRepository : ITrainerRepository
    {
        private readonly string _path;
        private readonly ILoggerService _logger;

        public TrainerRepository(ILoggerService logger, string? path = null)
        {
            _logger = logger;
            _path = path ?? Path.Combine(AppContext.BaseDirectory, "Data", "Trainers.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            if (!File.Exists(_path))
            {
                File.WriteAllLines(_path, new[]
                {
                    "# TrainerID | FullName | Specialization | Email",
                    "T01 | Giorgi Maisuradze | Strength | giorgi@fitzone.ge",
                    "T02 | Nino Beridze | Yoga | nino@fitzone.ge"
                });
            }
        }

        public List<Trainer> GetAll()
        {
            var list = new List<Trainer>();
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

        public Trainer? GetById(int trainerId) =>
            GetAll().FirstOrDefault(t => t.Id == trainerId);

        public void Add(Trainer trainer)
        {
            var all = GetAll();
            if (trainer.Id <= 0) trainer.Id = GenerateNextId();
            all.Add(trainer);
            SaveAll(all);
        }

        public void Update(Trainer trainer)
        {
            var all = GetAll();
            int idx = all.FindIndex(t => t.Id == trainer.Id);
            if (idx >= 0)
            {
                all[idx] = trainer;
                SaveAll(all);
            }
        }

        public void Delete(int trainerId)
        {
            var all = GetAll();
            all.RemoveAll(t => t.Id == trainerId);
            SaveAll(all);
        }

        public int GenerateNextId()
        {
            var all = GetAll();
            return all.Count == 0 ? 1 : all.Max(t => t.Id) + 1;
        }

        private void SaveAll(List<Trainer> trainers)
        {
            try
            {
                var lines = new List<string> { "# TrainerID | FullName | Specialization | Email" };
                lines.AddRange(trainers.Select(Serialize));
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

        private static string Serialize(Trainer t) =>
            string.Join(" | ", $"T{t.Id:D2}", t.FullName, t.Specialization, t.Email);

        private Trainer? Deserialize(string line)
        {
            try
            {
                var p = line.Split('|').Select(s => s.Trim()).ToArray();
                if (p.Length < 4)
                {
                    _logger.LogWarning("FileCorruption", $"Malformed trainer line: {line}");
                    return null;
                }

                string rawId = p[0].StartsWith("T", StringComparison.OrdinalIgnoreCase) ? p[0][1..] : p[0];
                if (!int.TryParse(rawId, out int id))
                {
                    _logger.LogWarning("FileCorruption", $"Invalid TrainerID in line: {line}");
                    return null;
                }

                return new Trainer
                {
                    Id = id,
                    FullName = p[1],
                    Specialization = p[2],
                    Email = p[3]
                };
            }
            catch (Exception ex)
            {
                _logger.LogError("FileParseError", $"Error parsing trainer line: {line}", ex);
                return null;
            }
        }
    }
}
