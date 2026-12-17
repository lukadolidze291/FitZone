using Fitness.Application.Services.Implementations;
using Fitness.Core.Models;
using Fitness.Infrastructure.Logging;
using Fitness.Infrastructure.Repositories;
using Fitness.UI.Menu;
using Microsoft.Extensions.Configuration;

namespace Fitness.UI
{
    internal class Program
    {
        static void Main(string[] args)
        {
            try
            {
                IConfiguration configuration = new ConfigurationBuilder()
                    .SetBasePath(AppContext.BaseDirectory)
                    .AddJsonFile("AppSettings.json", optional: false, reloadOnChange: true)
                    .AddJsonFile("AppSettings.Local.json", optional: true, reloadOnChange: true)
                    .Build();

                string configuredPath = configuration["Storage:UserFile"] ?? Path.Combine("Data", "User.txt");
                // Handle both relative and absolute paths
                string userFile = Path.IsPathRooted(configuredPath) 
                    ? configuredPath 
                    : Path.GetFullPath(configuredPath, AppContext.BaseDirectory);
                string dataDir = Path.GetDirectoryName(userFile)!;

                // Ensure data directory exists
                Directory.CreateDirectory(dataDir);

                var smtpSettings = new SmtpSettings
                {
                    Host = configuration["Smtp:Host"] ?? "smtp.gmail.com",
                    Port = int.TryParse(configuration["Smtp:Port"], out int port) ? port : 587,
                    EnableSsl = !bool.TryParse(configuration["Smtp:EnableSsl"], out bool ssl) || ssl,
                    UserName = configuration["Smtp:UserName"] ?? string.Empty,
                    Password = configuration["Smtp:Password"] ?? string.Empty,
                    FromAddress = configuration["Smtp:FromAddress"] ?? string.Empty
                };

                // Validate SMTP settings
                ValidateSmtpSettings(smtpSettings);

                // Infrastructure Layer
                var logger = new FileLoggerService(Path.Combine(dataDir, "ActivityLog.txt"));
                var userRepository = new UserRepository(userFile);
                var membershipRepository = new MembershipRepository(logger, Path.Combine(dataDir, "Memberships.txt"));
                var trainerRepository = new TrainerRepository(logger, Path.Combine(dataDir, "Trainers.txt"));
                var sessionRepository = new WorkoutSessionRepository(logger, Path.Combine(dataDir, "WorkoutSessions.txt"));
                var bookingRepository = new BookingRepository(logger, Path.Combine(dataDir, "Bookings.txt"));
                var visitRepository = new VisitRepository(logger, Path.Combine(dataDir, "Visits.txt"));
                var waitingListRepository = new WaitingListRepository(logger, Path.Combine(dataDir, "WaitingList.txt"));

                // Application Layer
                var userService = new UserServices(userRepository);
                var emailService = new EmailServices(smtpSettings);
                var membershipService = new MembershipService(membershipRepository, userRepository, emailService, logger);
                var trainerService = new TrainerService(trainerRepository, logger);
                var scheduleService = new ScheduleService(sessionRepository, trainerRepository, bookingRepository, userRepository, emailService, logger);
                var bookingService = new BookingService(bookingRepository, sessionRepository, membershipRepository, waitingListRepository, userRepository, emailService, logger);
                var visitService = new VisitService(visitRepository, membershipRepository, logger);

                // Log application startup
                logger.LogInfo("Application Startup", "FitZone management system started successfully");

                // Automatic 3-day expiration reminder check on startup
                int remindersCount = membershipService.SendExpiringReminders(3);
                if (remindersCount > 0)
                {
                    logger.LogInfo("Startup Reminders", $"Sent {remindersCount} membership expiration reminder(s)");
                }

                // UI Layer
                var mainMenu = new MainMenu(
                    userService,
                    configuration,
                    membershipService,
                    trainerService,
                    scheduleService,
                    bookingService,
                    visitService,
                    logger);

                mainMenu.DisplayMenu();

                logger.LogInfo("Application Shutdown", "FitZone management system closed normally");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Fatal Error: {ex.Message}");
                Console.WriteLine("Please check AppSettings.json and ensure all required settings are configured correctly.");
                Environment.Exit(1);
            }
        }

        private static void ValidateSmtpSettings(SmtpSettings settings)
        {
            if (string.IsNullOrWhiteSpace(settings.Host) || settings.Port <= 0)
            {
                Console.WriteLine("⚠️ Warning: SMTP Host or Port not properly configured. Email reminders will not work.");
                Console.WriteLine("   Configure Smtp:Host and Smtp:Port in AppSettings.json");
            }

            if (string.IsNullOrWhiteSpace(settings.UserName) || string.IsNullOrWhiteSpace(settings.Password))
            {
                Console.WriteLine("⚠️ Warning: SMTP UserName or Password not configured. Email reminders will not work.");
                Console.WriteLine("   Configure Smtp:UserName and Smtp:Password in AppSettings.json");
            }

            if (string.IsNullOrWhiteSpace(settings.FromAddress))
            {
                Console.WriteLine("⚠️ Warning: SMTP FromAddress not configured. Email reminders will not work.");
                Console.WriteLine("   Configure Smtp:FromAddress in AppSettings.json");
            }
        }
    }
}
