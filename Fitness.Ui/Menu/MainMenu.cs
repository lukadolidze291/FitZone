using Fitness.Core.Interfaces;
using Fitness.Core.Models;
using Microsoft.Extensions.Configuration;
using Spectre.Console;
using System.Security.Cryptography;
using System.Text;

namespace Fitness.UI.Menu
{
    public class MainMenu
    {
        private readonly IUserService _userService;
        private readonly IConfiguration _configuration;
        private readonly IMembershipService _membershipService;
        private readonly ITrainerService _trainerService;
        private readonly IScheduleService _scheduleService;
        private readonly IBookingService _bookingService;
        private readonly IVisitService _visitService;
        private readonly ILoggerService _logger;

        public MainMenu(
            IUserService userService,
            IConfiguration configuration,
            IMembershipService membershipService,
            ITrainerService trainerService,
            IScheduleService scheduleService,
            IBookingService bookingService,
            IVisitService visitService,
            ILoggerService logger)
        {
            _userService = userService;
            _configuration = configuration;
            _membershipService = membershipService;
            _trainerService = trainerService;
            _scheduleService = scheduleService;
            _bookingService = bookingService;
            _visitService = visitService;
            _logger = logger;
        }

        public void DisplayMenu()
        {
            while (true)
            {
                Console.WriteLine();
                Console.WriteLine("Welcome to the FitZone Fitness App!");
                Console.WriteLine("1. Sign Up (new member / manager)");
                Console.WriteLine("2. Log In (existing user)");
                Console.WriteLine("3. Exit");
                Console.Write("Choose: ");

                string? input = Console.ReadLine();
                if (input == null) return;

                switch (input.Trim())
                {
                    case "1":
                        HandleSignUp();
                        break;
                    case "2":
                        HandleLogin();
                        break;
                    case "3":
                        Console.WriteLine("Exiting the application...");
                        return;
                    default:
                        Console.WriteLine("Invalid choice. Please try again.");
                        break;
                }
            }
        }

        private void HandleSignUp()
        {
            Console.WriteLine();
            Console.WriteLine("Registering new user...");

            Console.Write("Username: ");
            string userName = Console.ReadLine() ?? "";

            Console.Write("Email: ");
            string email = Console.ReadLine() ?? "";

            Console.Write("Password: ");
            string password = ReadPassword();

            Console.Write("Secret word for manager/admin account (press Enter to skip): ");
            string secretInput = ReadPassword();

            UserRole role = UserRole.User;
            if (secretInput.Length > 0)
            {
                string adminSecret = _configuration["SecretWord"] ?? string.Empty;
                bool secretMatches = adminSecret.Length > 0 &&
                    CryptographicOperations.FixedTimeEquals(
                        Encoding.UTF8.GetBytes(secretInput),
                        Encoding.UTF8.GetBytes(adminSecret));
                if (!secretMatches)
                {
                    Console.WriteLine("Wrong secret word. Account was not created.");
                    return;
                }
                role = UserRole.Admin;
            }

            var result = _userService.RegisterUser(userName, email, password, role);
            if (result.Success)
            {
                _logger.LogInfo("UserRegistered", $"UserName={userName.Trim()}, Role={role}");
                Console.WriteLine($"Account created! You can now log in as {(role == UserRole.Admin ? "Manager" : "Member")}.");
            }
            else
            {
                Console.WriteLine($"Sign up failed: {result.Message}");
            }
        }

        private void HandleLogin()
        {
            Console.WriteLine();
            Console.WriteLine("Welcome back! Please enter your credentials.");

            Console.Write("Username or email: ");
            string name = Console.ReadLine() ?? "";

            Console.Write("Password: ");
            string password = ReadPassword();

            User? user = _userService.Login(name, password);
            if (user == null)
            {
                _logger.LogWarning("LoginFailed", $"Attempted login for '{name.Trim()}'");
                Console.WriteLine("Login failed: wrong credentials, or the account is deactivated.");
                return;
            }

            _logger.LogInfo("UserLoggedIn", $"UserId={user.Id}, UserName={user.UserName}, Role={user.Role}");

            if (user.Role == UserRole.Admin)
            {
                Console.WriteLine($"Manager access granted! Welcome, {user.UserName}.");
                new ManagerFitZoneMenu(
                    _userService,
                    user,
                    _trainerService,
                    _scheduleService,
                    _membershipService,
                    _bookingService,
                    _visitService,
                    _logger).Show();
            }
            else
            {
                Console.WriteLine($"Welcome, {user.UserName}.");
                new MemberFitZoneMenu(
                    user,
                    _membershipService,
                    _trainerService,
                    _scheduleService,
                    _bookingService,
                    _visitService).Show();
            }
        }

        private static string ReadPassword()
        {
            if (Console.IsInputRedirected)
            {
                return Console.ReadLine() ?? "";
            }

            var sb = new StringBuilder();
            while (true)
            {
                ConsoleKeyInfo key = Console.ReadKey(intercept: true);
                if (key.Key == ConsoleKey.Enter)
                {
                    Console.WriteLine();
                    return sb.ToString();
                }
                if (key.Key == ConsoleKey.Backspace)
                {
                    if (sb.Length > 0)
                    {
                        sb.Length--;
                        Console.Write(" ");
                    }
                }
                else if (!char.IsControl(key.KeyChar))
                {
                    sb.Append(key.KeyChar);
                    Console.Write('*');
                }
            }
        }
    }
}
