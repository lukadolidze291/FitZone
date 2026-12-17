using Fitness.Core.Interfaces;
using Fitness.Core.Models;

namespace Fitness.Application.Services.Implementations
{
    public class BookingService : IBookingService
    {
        private readonly IBookingRepository _bookingRepo;
        private readonly IWorkoutSessionRepository _sessionRepo;
        private readonly IMembershipRepository _membershipRepo;
        private readonly IWaitingListRepository _waitingListRepo;
        private readonly IUserRepository _userRepo;
        private readonly IEmailService _emailService;
        private readonly ILoggerService _logger;

        public BookingService(
            IBookingRepository bookingRepo,
            IWorkoutSessionRepository sessionRepo,
            IMembershipRepository membershipRepo,
            IWaitingListRepository waitingListRepo,
            IUserRepository userRepo,
            IEmailService emailService,
            ILoggerService logger)
        {
            _bookingRepo = bookingRepo;
            _sessionRepo = sessionRepo;
            _membershipRepo = membershipRepo;
            _waitingListRepo = waitingListRepo;
            _userRepo = userRepo;
            _emailService = emailService;
            _logger = logger;
        }

        public List<Booking> GetMemberBookings(int memberId) =>
            _bookingRepo.GetAll()
                .Where(b => b.MemberId == memberId)
                .OrderByDescending(b => b.BookedAt)
                .ToList();

        public List<WaitingListEntry> GetMemberWaitingList(int memberId) =>
            _waitingListRepo.GetAll()
                .Where(w => w.MemberId == memberId)
                .OrderBy(w => w.CreatedAt)
                .ToList();

        public (bool Success, string Message) BookSession(int memberId, string sessionId)
        {
            var session = _sessionRepo.GetById(sessionId);
            if (session == null)
                return (false, "Workout session not found.");

            if (session.IsCancelled)
                return (false, "Cannot book a cancelled session.");

            if (session.StartDateTime <= DateTime.Now)
                return (false, "Cannot book a session in the past.");

            var membership = _membershipRepo.GetByMemberId(memberId);
            if (membership == null || !membership.CanBook(session) || !membership.CanEnter(DateOnly.FromDateTime(session.StartDateTime)))
            {
                _logger.LogWarning("BookingRejectedMembership", $"MemberId={memberId} lacks a valid membership for SessionId={session.SessionId}");
                return (false, "Active membership with remaining visits covering the session date is required.");
            }

            // Prevent duplicate booking of the same session
            if (session.HasMember(memberId))
                return (false, "You have already booked this workout session.");

            // Check member time-slot overlap across all active bookings
            DateTime newEnd = session.StartDateTime.AddMinutes(session.DurationMinutes);
            var allSessions = _sessionRepo.GetAll().ToDictionary(s => s.SessionId, StringComparer.OrdinalIgnoreCase);
            var activeMemberBookings = _bookingRepo.GetAll()
                .Where(b => b.MemberId == memberId && b.Status == BookingStatus.Active)
                .ToList();

            foreach (var existingBooking in activeMemberBookings)
            {
                if (!allSessions.TryGetValue(existingBooking.SessionId, out var bookedSession) || bookedSession.IsCancelled)
                    continue;

                DateTime bookedEnd = bookedSession.StartDateTime.AddMinutes(bookedSession.DurationMinutes);
                if (session.StartDateTime < bookedEnd && bookedSession.StartDateTime < newEnd)
                {
                    _logger.LogWarning("BookingTimeConflict", $"MemberId={memberId} overlap between {session.SessionId} and {bookedSession.SessionId}");
                    return (false, $"Time conflict with your existing booking ({bookedSession.SessionId}: {bookedSession.WorkoutType} at {bookedSession.StartDateTime:yyyy-MM-dd HH:mm}).");
                }
            }

            // If full, place on waiting list (Bonus feature)
            if (session.AvailableSpots <= 0)
            {
                var existingWait = _waitingListRepo.GetAll()
                    .FirstOrDefault(w => w.MemberId == memberId && string.Equals(w.SessionId, session.SessionId, StringComparison.OrdinalIgnoreCase));
                if (existingWait != null)
                    return (false, "Session is full and you are already on its waiting list.");

                var entry = new WaitingListEntry
                {
                    EntryId = _waitingListRepo.GenerateNextId(),
                    MemberId = memberId,
                    SessionId = session.SessionId,
                    CreatedAt = DateTime.Now
                };
                _waitingListRepo.Add(entry);
                _logger.LogInfo("WaitingListAdded", $"EntryId={entry.EntryId}, MemberId={memberId}, SessionId={session.SessionId}");
                return (true, $"Session is currently full. You have been added to the waiting list (Entry {entry.EntryId}).");
            }

            if (!session.AddMember(memberId))
                return (false, "Could not reserve a spot in this session.");

            _sessionRepo.Update(session);

            var booking = new Booking
            {
                BookingId = _bookingRepo.GenerateNextId(),
                MemberId = memberId,
                SessionId = session.SessionId,
                BookedAt = DateTime.Now,
                Status = BookingStatus.Active
            };
            _bookingRepo.Add(booking);

            _logger.LogInfo("BookingCreated", $"BookingId={booking.BookingId}, MemberId={memberId}, SessionId={session.SessionId}");
            return (true, $"Booking confirmed! Booking ID: {booking.BookingId} for {session.WorkoutType} on {session.StartDateTime:yyyy-MM-dd HH:mm}.");
        }

        public (bool Success, string Message) CancelBooking(int memberId, string bookingId)
        {
            var booking = _bookingRepo.GetById(bookingId);
            if (booking == null)
                return (false, "Booking not found.");

            if (booking.MemberId != memberId)
            {
                _logger.LogWarning("UnauthorizedBookingCancel", $"MemberId={memberId} tried to cancel BookingId={bookingId} belonging to MemberId={booking.MemberId}");
                return (false, "You can only cancel your own bookings.");
            }

            if (booking.Status != BookingStatus.Active)
                return (false, "This booking is already cancelled.");

            var session = _sessionRepo.GetById(booking.SessionId);
            if (session == null)
                return (false, "Associated workout session not found.");

            if (session.StartDateTime <= DateTime.Now)
                return (false, "Cannot cancel a booking for a past or ongoing session.");

            booking.Status = BookingStatus.Cancelled;
            _bookingRepo.Update(booking);

            session.RemoveMember(memberId);
            _sessionRepo.Update(session);

            _logger.LogInfo("BookingCancelled", $"BookingId={booking.BookingId}, MemberId={memberId}, SessionId={session.SessionId}");

            // Bonus: Promote first eligible member from waiting list
            string promotionNote = PromoteNextFromWaitingList(session);
            return (true, $"Booking {booking.BookingId} cancelled.{promotionNote}");
        }

        private string PromoteNextFromWaitingList(WorkoutSession session)
        {
            var candidates = _waitingListRepo.GetAll()
                .Where(w => string.Equals(w.SessionId, session.SessionId, StringComparison.OrdinalIgnoreCase))
                .OrderBy(w => w.CreatedAt)
                .ToList();

            foreach (var candidate in candidates)
            {
                _waitingListRepo.Remove(candidate.EntryId);
                var autoBook = BookSession(candidate.MemberId, session.SessionId);
                if (autoBook.Success)
                {
                    var user = _userRepo.GetAll().FirstOrDefault(u => u.Id == candidate.MemberId);
                    if (user != null)
                    {
                        _emailService.SendEmail(
                            user.Email,
                            $"FitZone Spot Available: {session.WorkoutType} ({session.SessionId})",
                            $"Hello {user.UserName},\n\nA spot opened up for '{session.WorkoutType}' on {session.StartDateTime:yyyy-MM-dd HH:mm}, and you have been automatically booked from the waiting list!\n\n— FitZone Team");
                    }
                    _logger.LogInfo("WaitingListPromoted", $"MemberId={candidate.MemberId} promoted into SessionId={session.SessionId}");
                    return $" Next member on waiting list (Member #{candidate.MemberId}) was automatically booked.";
                }
            }

            return string.Empty;
        }

        public int SendUpcomingWorkoutReminders(int hoursAhead = 24)
        {
            DateTime now = DateTime.Now;
            DateTime cutoff = now.AddHours(hoursAhead);
            var sessions = _sessionRepo.GetAll()
                .Where(s => !s.IsCancelled && s.StartDateTime > now && s.StartDateTime <= cutoff)
                .ToDictionary(s => s.SessionId, StringComparer.OrdinalIgnoreCase);

            var users = _userRepo.GetAll().ToDictionary(u => u.Id);
            var activeBookings = _bookingRepo.GetAll()
                .Where(b => b.Status == BookingStatus.Active && sessions.ContainsKey(b.SessionId))
                .ToList();

            int sent = 0;
            foreach (var booking in activeBookings)
            {
                if (!users.TryGetValue(booking.MemberId, out var user)) continue;
                var session = sessions[booking.SessionId];

                var res = _emailService.SendEmail(
                    user.Email,
                    $"FitZone Upcoming Workout: {session.WorkoutType}",
                    $"Hello {user.UserName},\n\nReminder: You are booked for '{session.WorkoutType}' ({session.SessionId}) starting at {session.StartDateTime:yyyy-MM-dd HH:mm}.\n\n— FitZone Team");

                if (res.Success)
                {
                    sent++;
                    _logger.LogInfo("WorkoutReminderSent", $"Sent to {user.Email} for SessionId={session.SessionId}");
                }
                else
                {
                    _logger.LogError("WorkoutReminderFailed", $"Failed sending to {user.Email}: {res.Message}");
                }
            }
            return sent;
        }
    }
}
