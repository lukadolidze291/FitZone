using Fitness.Core.Interfaces;
using Fitness.Core.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Fitness.UI.Menu
{
    public class AdminMenu
    {
        private readonly IUserService _userService;
        private readonly User _currentUser;

        public AdminMenu(IUserService userService, User currentUser)
        {
            _userService = userService;
            _currentUser = currentUser;
        }

        public void Show()
        {
            while (true)
            {
                Console.WriteLine();
                Console.WriteLine("=== Admin Menu ===");
                Console.WriteLine("1. List all users");
                Console.WriteLine("2. Activate / deactivate a user");
                Console.WriteLine("3. Delete a user");
                Console.WriteLine("4. Log out");
                Console.Write("Choose: ");

                string? input = Console.ReadLine();
                if (input == null) return; // input closed (Ctrl+Z / Ctrl+D)

                switch (input.Trim())
                {
                    case "1":
                        ListUsers();
                        break;
                    case "2":
                        ToggleActive();
                        break;
                    case "3":
                        DeleteUser();
                        break;
                    case "4":
                        Console.WriteLine("Logged out.");
                        return;
                    default:
                        Console.WriteLine("Invalid choice. Please try again.");
                        break;
                }
            }
        }

        private void ListUsers()
        {
            var users = _userService.GetAllUsers();
            if (users.Count == 0)
            {
                Console.WriteLine("No users yet.");
                return;
            }
            foreach (var user in users)
            {
                Console.WriteLine(user);
            }
        }

        private void ToggleActive()
        {
            int? id = AskForUserId("Id of the user to activate/deactivate: ");
            if (id == null) return;

            if (id == _currentUser.Id)
            {
                Console.WriteLine("You cannot deactivate your own account.");
                return;
            }

            var user = _userService.GetAllUsers().FirstOrDefault(u => u.Id == id);
            if (user == null)
            {
                Console.WriteLine("No user with that Id.");
                return;
            }

            var result = _userService.SetActive(user.Id, !user.IsActive);
            Console.WriteLine(result.Message);
        }

        private void DeleteUser()
        {
            int? id = AskForUserId("Id of the user to delete: ");
            if (id == null) return;

            if (id == _currentUser.Id)
            {
                Console.WriteLine("You cannot delete your own account.");
                return;
            }

            var result = _userService.DeleteUser(id.Value);
            Console.WriteLine(result.Message);
        }

        private static int? AskForUserId(string prompt)
        {
            Console.Write(prompt);
            if (int.TryParse(Console.ReadLine(), out int id))
            {
                return id;
            }
            Console.WriteLine("Please enter a number.");
            return null;
        }
    }
}
