using Fitness.Core.Interfaces;
using Fitness.Core.Models;

namespace Fitness.Infrastructure.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly string _path;

        public UserRepository(string? path = null)
        {
            _path = path ?? Path.Combine(AppContext.BaseDirectory, "Data", "User.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            if (!File.Exists(_path))
            {
                File.WriteAllText(_path, string.Empty);
            }
        }

        public void AddUser(User user)
        {
            var users = GetAll();
            user.Id = users.Count == 0 ? 1 : users.Max(u => u.Id) + 1;
            File.AppendAllLines(_path, new[] { Serialize(user) });
        }

        public List<User> GetAll()
        {
            var users = new List<User>();
            foreach (var line in File.ReadAllLines(_path))
            {
                var user = Deserialize(line);
                if (user != null)
                {
                    users.Add(user);
                }
            }
            return users;
        }

        public User? GetByUserName(string userName) =>
            GetAll().FirstOrDefault(u => string.Equals(u.UserName, userName, StringComparison.OrdinalIgnoreCase));

        public User? GetByEmail(string email) =>
            GetAll().FirstOrDefault(u => string.Equals(u.Email, email, StringComparison.OrdinalIgnoreCase));

        public void Update(User user)
        {
            var users = GetAll();
            int index = users.FindIndex(u => u.Id == user.Id);
            if (index >= 0)
            {
                users[index] = user;
                SaveAll(users);
            }
        }

        public void Delete(int id)
        {
            var users = GetAll();
            users.RemoveAll(u => u.Id == id);
            SaveAll(users);
        }

        private void SaveAll(List<User> users)
        {
            // Write to a temp file first, then swap it in, so a crash mid-write cannot leave a half-empty User.txt.
            string tempPath = _path + ".tmp";
            File.WriteAllLines(tempPath, users.Select(Serialize));
            File.Move(tempPath, _path, overwrite: true);
        }


        private static string Serialize(User u) =>
            string.Join("|", u.Id, u.UserName, u.Email, u.Password, u.IsVerified, u.IsActive, u.Role, u.LastLogin?.ToString("O") ?? "");

        private static User? Deserialize(string line)
        {
            if (string.IsNullOrWhiteSpace(line)) return null;

            var p = line.Split('|');
            if (p.Length < 7 || !int.TryParse(p[0], out int id)) return null;

            return new User
            {
                Id = id,
                UserName = p[1],
                Email = p[2],
                Password = p[3],
                IsVerified = bool.TryParse(p[4], out bool verified) && verified,
                IsActive = bool.TryParse(p[5], out bool active) && active,
                Role = Enum.TryParse(p[6], out UserRole role) ? role : UserRole.User,
                LastLogin = p.Length > 7 && DateTime.TryParse(p[7], out var lastLogin) ? lastLogin : null
            };
        }
    }
}