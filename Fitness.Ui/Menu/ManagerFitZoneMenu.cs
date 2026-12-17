using Fitness.Core.Interfaces;
using Fitness.Core.Models;
using System.Globalization;

namespace Fitness.UI.Menu
{
    public class ManagerFitZoneMenu
    {
        private readonly IUserService _userService;
        private readonly User _currentUser;
        private readonly ITrainerService _trainerService;
        private readonly IScheduleService _scheduleService;
        private readonly IMembershipService _membershipService;
        private readonly IBookingService _bookingService;
        private readonly IVisitService _visitService;
        private readonly ILoggerService _logger;

        public ManagerFitZoneMenu(
            IUserService userService,
            User currentUser,
            ITrainerService trainerService,
            IScheduleService scheduleService,
            IMembershipService membershipService,
            IBookingService bookingService,
            IVisitService visitService,
            ILoggerService logger)
        {
            _userService = userService;
            _currentUser = currentUser;
            _trainerService = trainerService;
            _scheduleService = scheduleService;
            _membershipService = membershipService;
            _bookingService = bookingService;
            _visitService = visitService;
            _logger = logger;
        }

        public void Show()
        {
            while (true)
            {
                Console.WriteLine();
                Console.WriteLine($"=== FitZone Manager Menu ({_currentUser.UserName}) ===");
                Console.WriteLine("1. Manage Users (List / Activate / Deactivate / Delete)");
                Console.WriteLine("2. View / Add / Edit Trainers");
                Console.WriteLine("3. View / Create Workout Sessions");
                Console.WriteLine("4. Cancel a Workout Session (with member email notifications)");
                Console.WriteLine("5. LINQ Statistics & Busiest Trainer");
                Console.WriteLine("6. Send SMTP Reminders (3-day expiry & upcoming workouts)");
                Console.WriteLine("7. View Activity & Error Logs");
                Console.WriteLine("8. Log out");
                Console.Write("Choose: ");

                string? input = Console.ReadLine();
                if (input == null) return;

                switch (input.Trim())
                {
                    case "1":
                        new AdminMenu(_userService, _currentUser).Show();
                        break;
                    case "2":
                        ManageTrainers();
                        break;
                    case "3":
                        ManageSessions();
                        break;
                    case "4":
                        HandleCancelSession();
                        break;
                    case "5":
                        ShowStatistics();
                        break;
                    case "6":
                        SendReminders();
                        break;
                    case "7":
                        ShowLogs();
                        break;
                    case "8":
                        Console.WriteLine("Logged out.");
                        return;
                    default:
                        Console.WriteLine("Invalid choice. Please try again.");
                        break;
                }
            }
        }

        private void ManageTrainers()
        {
            Console.WriteLine("\n--- Trainers ---");
            foreach (var t in _trainerService.GetAllTrainers())
            {
                Console.WriteLine($"T{t.Id:D2} (ID: {t.Id}) | {t.FullName} | {t.Specialization} | {t.Email}");
            }

            Console.WriteLine("\n1. Add Trainer | 2. Edit Trainer | Enter to go back");
            string? op = Console.ReadLine()?.Trim();
            if (op == "1")
            {
                Console.Write("Full Name: ");
                string name = Console.ReadLine() ?? "";
                Console.Write("Specialization: ");
                string spec = Console.ReadLine() ?? "";
                Console.Write("Email: ");
                string email = Console.ReadLine() ?? "";

                var res = _trainerService.AddTrainer(name, spec, email);
                Console.WriteLine(res.Message);
            }
            else if (op == "2")
            {
                Console.Write("Trainer ID number (e.g. 1 for T01): ");
                if (!int.TryParse(Console.ReadLine(), out int tid))
                {
                    Console.WriteLine("Invalid ID.");
                    return;
                }
                Console.Write("New Full Name: ");
                string name = Console.ReadLine() ?? "";
                Console.Write("New Specialization: ");
                string spec = Console.ReadLine() ?? "";
                Console.Write("New Email: ");
                string email = Console.ReadLine() ?? "";

                var res = _trainerService.EditTrainer(tid, name, spec, email);
                Console.WriteLine(res.Message);
            }
        }

        private void ManageSessions()
        {
            var trainers = _trainerService.GetAllTrainers().ToDictionary(t => t.Id);
            Console.WriteLine("\n--- Current Sessions ---");
            foreach (var s in _scheduleService.GetAllSessions())
            {
                string tName = trainers.TryGetValue(s.TrainerId, out var t) ? t.FullName : $"T{s.TrainerId:D2}";
                string status = s.IsCancelled ? "CANCELLED" : $"{s.OccupiedSpots}/{s.Capacity} booked";
                Console.WriteLine($"{s.SessionId} | {s.WorkoutType} | {tName} | {s.StartDateTime:yyyy-MM-dd HH:mm} ({s.DurationMinutes}m) | {status}");
            }

            Console.Write("\nCreate a new session? (y/n): ");
            if (!string.Equals(Console.ReadLine()?.Trim(), "y", StringComparison.OrdinalIgnoreCase)) return;

            Console.Write("Trainer ID number (e.g. 1 for T01): ");
            if (!int.TryParse(Console.ReadLine(), out int trainerId))
            {
                Console.WriteLine("Invalid trainer ID.");
                return;
            }

            Console.Write("Workout Type (e.g. Yoga, HIIT, Strength): ");
            string type = Console.ReadLine() ?? "";

            Console.Write("Start Date & Time (yyyy-MM-dd HH:mm): ");
            if (!DateTime.TryParseExact(Console.ReadLine()?.Trim(), "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime startDt))
            {
                Console.WriteLine("Invalid date/time format.");
                return;
            }

            Console.Write("Duration (minutes): ");
            if (!int.TryParse(Console.ReadLine(), out int duration))
            {
                Console.WriteLine("Invalid duration.");
                return;
            }

            Console.Write("Capacity: ");
            if (!int.TryParse(Console.ReadLine(), out int capacity))
            {
                Console.WriteLine("Invalid capacity.");
                return;
            }

            var res = _scheduleService.CreateSession(trainerId, type, startDt, duration, capacity);
            Console.WriteLine(res.Message);
        }

        private void HandleCancelSession()
        {
            Console.Write("Enter Session ID to cancel (e.g. WS101): ");
            string? sessionId = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(sessionId)) return;

            var res = _scheduleService.CancelSession(sessionId.Trim());
            Console.WriteLine(res.Message);
        }

        private void ShowStatistics()
        {
            Console.WriteLine("\n--- FitZone Statistics (LINQ GroupBy & Count) ---");
            var (busiest, count) = _scheduleService.GetBusiestTrainer();
            if (busiest != null)
            {
                Console.WriteLine($"Busiest Trainer: {busiest.FullName} ({busiest.Specialization}) with {count} active session(s).");
            }
            else
            {
                Console.WriteLine("No active sessions recorded yet.");
            }

            Console.WriteLine("\nTrainer Breakdown:");
            foreach (var stat in _scheduleService.GetTrainerStatistics())
            {
                Console.WriteLine($"- {stat.TrainerName} ({stat.Specialization}): {stat.SessionCount} session(s), {stat.TotalBookings} total booking(s)");
            }

            Console.WriteLine($"\nTotal Recorded Club Visits: {_visitService.GetAllVisits().Count}");
        }

        private void SendReminders()
        {
            int expirySent = _membershipService.SendExpiringReminders(3);
            int workoutSent = _bookingService.SendUpcomingWorkoutReminders(24);
            Console.WriteLine($"SMTP Reminder Run Complete: {expirySent} membership expiration reminder(s) sent, {workoutSent} workout reminder(s) sent.");
        }

        private void ShowLogs()
        {
            Console.WriteLine("\n--- Recent Activity & Error Logs ---");
            var logs = _logger.GetRecentLogs(30);
            if (logs.Count == 0)
            {
                Console.WriteLine("No logs recorded yet.");
                return;
            }
            foreach (var line in logs)
            {
                Console.WriteLine(line);
            }
        }
    }
}
