using Fitness.Core.Models;

namespace Fitness.Core.Interfaces
{
    public interface IUserRepository
    {
        void AddUser(User user);
        List<User> GetAll();
        User? GetByUserName(string userName);
        User? GetByEmail(string email);
        void Update(User user);
        void Delete(int id);
    }
}