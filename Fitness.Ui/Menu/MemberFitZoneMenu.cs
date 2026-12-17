using Fitness.Core.Interfaces;
using Fitness.Core.Models;
using System.Globalization;

namespace Fitness.UI.Menu
{
    public class MemberFitZoneMenu
    {
        private readonly User _currentUser;
        private readonly IMembershipService _membershipService;
        private readonly ITrainerService _trainerService;
        private readonly IScheduleService _scheduleService;
        private readonly IBookingService _bookingService;
        private readonly IVisitService _visitService;

        public MemberFitZoneMenu(
            User currentUser,
            IMembershipService membershipService,
            ITrainerService trainerService,
            IScheduleService scheduleService,
            IBookingService bookingService,
            IVisitService visitService)
        {
            _currentUser = currentUser;
            _membershipService = membershipService;
            _trainerService = trainerService;
            _scheduleService = scheduleService;
            _bookingService = bookingService;
            _visitService = visitService;
        }

        public void Show()
        {
            while (true)
            {
                Console.WriteLine();
                Console.WriteLine($"=== FitZone Member Menu ({_currentUser.UserName}) ===");
                Console.WriteLine("1. View my profile & membership status");
                Console.WriteLine("2. View membership plans & purchase / renew");
                Console.WriteLine("3. View trainers & workout schedule");
                Console.WriteLine("4. Search available workouts (LINQ filter)");
                Console.WriteLine("5. Book a workout session");
                Console.WriteLine("6. My bookings & cancel a booking");
                Console.WriteLine("7. Register a club visit (Check-in)");
                Console.WriteLine("8. View my visit history");
                Console.WriteLine("9. Log out");
                Console.Write("Choose: ");

                string? input = Console.ReadLine();
                if (input == null) return;

                switch (input.Trim())
                {
                    case "1":
                        ShowProfileAndMembership();
                        break;
                    case "2":
                        HandleMembershipPurchaseOrRenew();
                        break;
                    case "3":
                        ShowTrainersAndSchedule();
                        break;
                    case "4":
                        SearchWorkouts();
                        break;
                    case "5":
                        HandleBookSession();
                        break;
                    case "6":
                        HandleMyBookingsAndCancel();
                        break;
                    case "7":
                        var visitRes = _visitService.RegisterVisit(_currentUser.Id);
                        Console.WriteLine(visitRes.Message);
                        break;
                    case "8":
                        ShowVisitHistory();
                        break;
                    case "9":
                        Console.WriteLine("Logged out.");
                        return;
                    default:
                        Console.WriteLine("Invalid choice. Please try again.");
                        break;
                }
            }
        }

        private void ShowProfileAndMembership()
        {
            Console.WriteLine(_currentUser);
            var ms = _membershipService.GetMemberMembership(_currentUser.Id);
            if (ms == null)
            {
                Console.WriteLine("Membership: None (purchase a Basic or Premium plan in option 2).");
                return;
            }
            string visits = ms.RemainingVisits.HasValue ? ms.RemainingVisits.Value.ToString() : "Unlimited";
            Console.WriteLine($"Membership: {ms.MembershipId} | Type: {ms.Type} | Valid: {ms.StartDate:yyyy-MM-dd} to {ms.EndDate:yyyy-MM-dd} | Remaining Visits: {visits} | Status: {ms.Status}");
        }

        private void HandleMembershipPurchaseOrRenew()
        {
            Console.WriteLine("\n--- Available Membership Plans ---");
            foreach (var plan in _membershipService.GetAvailablePlans())
            {
                string limit = plan.GetVisitLimit()?.ToString() ?? "Unlimited";
                string benefits = plan.Type == "Basic"
                    ? "Standard gym & group class access (up to 6 visits/month)"
                    : "Unlimited visits, priority access & all group classes";
                Console.WriteLine($"- {plan.Type}: {plan.GetPrice():C} / 30 days | Visits: {limit} | {benefits}");
            }

            Console.Write("Enter plan to purchase/renew (Basic / Premium) or press Enter to go back: ");
            string? choice = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(choice)) return;

            var result = _membershipService.PurchaseOrRenew(_currentUser.Id, choice, 30);
            Console.WriteLine(result.Message);
        }

        private void ShowTrainersAndSchedule()
        {
            var trainers = _trainerService.GetAllTrainers().ToDictionary(t => t.Id);
            Console.WriteLine("\n--- FitZone Trainers ---");
            foreach (var t in trainers.Values)
            {
                Console.WriteLine($"T{t.Id:D2} | {t.FullName} | Specialization: {t.Specialization} | {t.Email}");
            }

            Console.WriteLine("\n--- Workout Schedule ---");
            var sessions = _scheduleService.GetAllSessions();
            if (sessions.Count == 0)
            {
                Console.WriteLine("No workout sessions scheduled yet.");
                return;
            }

            foreach (var s in sessions)
            {
                string trainerName = trainers.TryGetValue(s.TrainerId, out var t) ? $"{t.FullName} ({t.Specialization})" : $"T{s.TrainerId:D2}";
                string status = s.IsCancelled ? "CANCELLED" : $"{s.AvailableSpots}/{s.Capacity} spots available";
                Console.WriteLine($"{s.SessionId} | {s.WorkoutType} | Trainer: {trainerName} | {s.StartDateTime:yyyy-MM-dd HH:mm} ({s.DurationMinutes} min) | {status}");
            }
        }

        private void SearchWorkouts()
        {
            Console.Write("Filter by Date (yyyy-MM-dd, optional): ");
            string? dateStr = Console.ReadLine();
            DateOnly? date = DateOnly.TryParseExact(dateStr?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;

            Console.Write("Filter by Workout Type (e.g. Yoga, Strength, optional): ");
            string? type = Console.ReadLine();

            Console.Write("Filter by Trainer ID number (e.g. 1 for T01, optional): ");
            string? tidStr = Console.ReadLine();
            int? trainerId = int.TryParse(tidStr?.Trim(), out int tid) ? tid : null;

            var trainers = _trainerService.GetAllTrainers().ToDictionary(t => t.Id);
            var matches = _scheduleService.SearchAvailableSessions(date, type, trainerId);

            Console.WriteLine($"\nFound {matches.Count} available session(s):");
            foreach (var s in matches)
            {
                string trainerName = trainers.TryGetValue(s.TrainerId, out var t) ? t.FullName : $"T{s.TrainerId:D2}";
                Console.WriteLine($"{s.SessionId} | {s.WorkoutType} | Trainer: {trainerName} | {s.StartDateTime:yyyy-MM-dd HH:mm} | Available: {s.AvailableSpots}/{s.Capacity}");
            }
        }

        private void HandleBookSession()
        {
            ShowTrainersAndSchedule();
            Console.Write("\nEnter Session ID to book (e.g. WS101): ");
            string? sessionId = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(sessionId)) return;

            var result = _bookingService.BookSession(_currentUser.Id, sessionId.Trim());
            Console.WriteLine(result.Message);
        }

        private void HandleMyBookingsAndCancel()
        {
            var bookings = _bookingService.GetMemberBookings(_currentUser.Id);
            var sessions = _scheduleService.GetAllSessions().ToDictionary(s => s.SessionId, StringComparer.OrdinalIgnoreCase);

            Console.WriteLine("\n--- My Bookings ---");
            if (bookings.Count == 0)
            {
                Console.WriteLine("You have no bookings.");
            }
            else
            {
                foreach (var b in bookings)
                {
                    string info = sessions.TryGetValue(b.SessionId, out var s)
                        ? $"{s.WorkoutType} on {s.StartDateTime:yyyy-MM-dd HH:mm}"
                        : b.SessionId;
                    Console.WriteLine($"{b.BookingId} | Session: {b.SessionId} ({info}) | Status: {b.Status}");
                }
            }

            var waitList = _bookingService.GetMemberWaitingList(_currentUser.Id);
            if (waitList.Count > 0)
            {
                Console.WriteLine("\n--- My Waiting List Entries ---");
                foreach (var w in waitList)
                {
                    Console.WriteLine($"{w.EntryId} | Session: {w.SessionId} | Joined: {w.CreatedAt:yyyy-MM-dd HH:mm}");
                }
            }

            Console.Write("\nEnter Booking ID to cancel (or press Enter to go back): ");
            string? bookingId = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(bookingId)) return;

            var cancelRes = _bookingService.CancelBooking(_currentUser.Id, bookingId.Trim());
            Console.WriteLine(cancelRes.Message);
        }

        private void ShowVisitHistory()
        {
            var visits = _visitService.GetMemberVisits(_currentUser.Id);
            Console.WriteLine("\n--- My Club Visits ---");
            if (visits.Count == 0)
            {
                Console.WriteLine("No visits recorded yet.");
                return;
            }
            foreach (var v in visits)
            {
                Console.WriteLine($"{v.VisitId} | Checked in at: {v.VisitedAt:yyyy-MM-dd HH:mm}");
            }
        }
    }
}
