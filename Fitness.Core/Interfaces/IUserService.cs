using Fitness.Core.Models;

namespace Fitness.Core.Interfaces
{
    public interface IUserService
    {
        (bool Success, string Message) RegisterUser(string userName, string email, string password, UserRole role);
        User? Login(string userNameOrEmail, string password);
        List<User> GetAllUsers();
        (bool Success, string Message) SetActive(int userId, bool isActive);
        (bool Success, string Message) DeleteUser(int userId);
    }
}