using Fitness.Core.Interfaces;
using Fitness.Core.Models;
using System.Security.Cryptography;

namespace Fitness.Application.Services.Implementations
{
    public class UserServices : IUserService
    {
        private readonly IUserRepository _userRepository;

        public UserServices(IUserRepository userRepository)
        {
            _userRepository = userRepository;
        }

        public (bool Success, string Message) RegisterUser(string userName, string email, string password, UserRole role)
        {
            userName = userName.Trim();
            email = email.Trim();

            if (userName.Length < 3)
                return (false, "Username must be at least 3 characters.");
            if (!email.Contains('@') || email.Contains(' '))
                return (false, "Please enter a valid email address.");
            if (password.Length < 6)
                return (false, "Password must be at least 6 characters.");
            if (userName.Contains('|') || email.Contains('|'))
                return (false, "The '|' character is not allowed.");
            if (_userRepository.GetByUserName(userName) != null)
                return (false, "That username is already taken.");
            if (_userRepository.GetByEmail(email) != null)
                return (false, "That email is already registered.");

            var user = new User
            {
                UserName = userName,
                Email = email,
                Password = HashPassword(password),
                Role = role,
                IsActive = true,
                IsVerified = true
            };
            _userRepository.AddUser(user);
            return (true, string.Empty);
        }

        public User? Login(string userNameOrEmail, string password)
        {
            userNameOrEmail = userNameOrEmail.Trim();
            var user = _userRepository.GetByUserName(userNameOrEmail)
                       ?? _userRepository.GetByEmail(userNameOrEmail);

            if (user == null || !user.IsActive) return null;

            if (!VerifyPassword(password, user.Password)) return null;

            // Update last login timestamp and save to User.txt
            user.LastLogin = DateTime.Now;
            _userRepository.Update(user);

            return user;
        }

        public List<User> GetAllUsers() => _userRepository.GetAll();

        public (bool Success, string Message) SetActive(int userId, bool isActive)
        {
            var user = _userRepository.GetAll().FirstOrDefault(u => u.Id == userId);
            if (user == null) return (false, "No user with that Id.");
            user.IsActive = isActive;
            _userRepository.Update(user);
            return (true, isActive ? "User activated." : "User deactivated.");
        }

        public (bool Success, string Message) DeleteUser(int userId)
        {
            if (_userRepository.GetAll().All(u => u.Id != userId))
                return (false, "No user with that Id.");
            _userRepository.Delete(userId);
            return (true, "User deleted.");
        }

        private static string HashPassword(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(16);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
            return Convert.ToBase64String(salt) + "." + Convert.ToBase64String(hash);
        }

        private static bool VerifyPassword(string password, string stored)
        {
            try
            {
                var parts = stored.Split('.');
                if (parts.Length != 2) return false;

                byte[] salt = Convert.FromBase64String(parts[0]);
                byte[] expected = Convert.FromBase64String(parts[1]);
                byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, expected.Length);
                return CryptographicOperations.FixedTimeEquals(actual, expected);
            }
            catch (FormatException)
            {
                return false;
            }
        }
    }
}