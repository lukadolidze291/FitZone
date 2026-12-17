using Fitness.Core.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Fitness.UI.Menu
{
    public class UserMenu
    {
        private readonly User _currentUser;

        public UserMenu(User currentUser)
        {
            _currentUser = currentUser;
        }

        public void Show()
        {
            while (true)
            {
                Console.WriteLine();
                Console.WriteLine("=== User Menu ===");
                Console.WriteLine("1. My profile");
                Console.WriteLine("2. Log out");
                Console.Write("Choose: ");

                string? input = Console.ReadLine();
                if (input == null) return; // input closed (Ctrl+Z / Ctrl+D)

                switch (input.Trim())
                {
                    case "1":
                        Console.WriteLine(_currentUser);
                        break;
                    case "2":
                        Console.WriteLine("Logged out.");
                        return;
                    default:
                        Console.WriteLine("Invalid choice. Please try again.");
                        break;
                }
            }
        }
    }
}
