using Fitness.Core.Interfaces;
using Fitness.Core.Models;

namespace Fitness.Application.Services.Implementations
{
    public class ScheduleService : IScheduleService
    {
        private readonly IWorkoutSessionRepository _sessionRepo;
        private readonly ITrainerRepository _trainerRepo;
        private readonly IBookingRepository _bookingRepo;
        private readonly IUserRepository _userRepo;
        private readonly IEmailService _emailService;
        private readonly ILoggerService _logger;

        public ScheduleService(
            IWorkoutSessionRepository sessionRepo,
            ITrainerRepository trainerRepo,
            IBookingRepository bookingRepo,
            IUserRepository userRepo,
            IEmailService emailService,
            ILoggerService logger)
        {
            _sessionRepo = sessionRepo;
            _trainerRepo = trainerRepo;
            _bookingRepo = bookingRepo;
            _userRepo = userRepo;
            _emailService = emailService;
            _logger = logger;
        }

        public List<WorkoutSession> GetAllSessions() =>
            _sessionRepo.GetAll().OrderBy(s => s.StartDateTime).ToList();

        public List<WorkoutSession> SearchAvailableSessions(DateOnly? date = null, string? workoutType = null, int? trainerId = null)
        {
            var query = _sessionRepo.GetAll()
                .Where(s => !s.IsCancelled && s.StartDateTime > DateTime.Now && s.AvailableSpots > 0);

            if (date.HasValue)
            {
                query = query.Where(s => DateOnly.FromDateTime(s.StartDateTime) == date.Value);
            }

            if (!string.IsNullOrWhiteSpace(workoutType))
            {
                string term = workoutType.Trim();
                query = query.Where(s => s.WorkoutType.Contains(term, StringComparison.OrdinalIgnoreCase));
            }

            if (trainerId.HasValue)
            {
                query = query.Where(s => s.TrainerId == trainerId.Value);
            }

            return query.OrderBy(s => s.StartDateTime).ToList();
        }

        public (bool Success, string Message, WorkoutSession? Session) CreateSession(
            int trainerId,
            string workoutType,
            DateTime startDateTime,
            int durationMinutes,
            int capacity)
        {
            var trainer = _trainerRepo.GetById(trainerId);
            if (trainer == null)
                return (false, "Selected trainer does not exist.", null);

            if (string.IsNullOrWhiteSpace(workoutType) || workoutType.Contains('|'))
                return (false, "Please enter a valid workout type without '|'.", null);

            if (startDateTime <= DateTime.Now)
                return (false, "Cannot create a workout session in the past.", null);

            if (durationMinutes <= 0 || capacity <= 0)
                return (false, "Duration and capacity must be greater than zero.", null);

            DateTime endDateTime = startDateTime.AddMinutes(durationMinutes);

            // Check trainer overlap with existing active sessions
            bool hasOverlap = _sessionRepo.GetAll()
                .Where(s => !s.IsCancelled && s.TrainerId == trainerId)
                .Any(existing =>
                {
                    DateTime existingEnd = existing.StartDateTime.AddMinutes(existing.DurationMinutes);
                    return startDateTime < existingEnd && existing.StartDateTime < endDateTime;
                });

            if (hasOverlap)
            {
                _logger.LogWarning("SessionCreateOverlap", $"Trainer T{trainerId:D2} already has an overlapping session at {startDateTime:yyyy-MM-dd HH:mm}");
                return (false, $"Trainer {trainer.FullName} is already assigned to an overlapping session.", null);
            }

            var session = new WorkoutSession
            {
                SessionId = _sessionRepo.GenerateNextId(),
                TrainerId = trainerId,
                WorkoutType = workoutType.Trim(),
                StartDateTime = startDateTime,
                DurationMinutes = durationMinutes,
                Capacity = capacity
            };

            _sessionRepo.Add(session);
            _logger.LogInfo("SessionCreated", $"SessionId={session.SessionId}, Trainer=T{trainerId:D2}, Type={session.WorkoutType}, Start={startDateTime:yyyy-MM-dd HH:mm}, Capacity={capacity}");
            return (true, $"Workout session {session.SessionId} created.", session);
        }

        public (bool Success, string Message) CancelSession(string sessionId)
        {
            var session = _sessionRepo.GetById(sessionId);
            if (session == null)
                return (false, "Session not found.");

            if (session.IsCancelled)
                return (false, "This session is already cancelled.");

            if (session.StartDateTime <= DateTime.Now)
                return (false, "Cannot cancel a session that has already started or passed.");

            session.Cancel();
            _sessionRepo.Update(session);

            var users = _userRepo.GetAll().ToDictionary(u => u.Id);
            var activeBookings = _bookingRepo.GetAll()
                .Where(b => string.Equals(b.SessionId, session.SessionId, StringComparison.OrdinalIgnoreCase) && b.Status == BookingStatus.Active)
                .ToList();

            int notified = 0;
            foreach (var booking in activeBookings)
            {
                booking.Status = BookingStatus.SessionCancelled;
                _bookingRepo.Update(booking);

                if (users.TryGetValue(booking.MemberId, out var user))
                {
                    string subject = $"FitZone Session Cancelled: {session.WorkoutType} ({session.SessionId})";
                    string body = $"Hello {user.UserName},\n\nYour booked workout session '{session.WorkoutType}' scheduled for {session.StartDateTime:yyyy-MM-dd HH:mm} has been cancelled.\nYour booking ({booking.BookingId}) has been cancelled automatically.\n\n— FitZone Team";
                    var emailResult = _emailService.SendEmail(user.Email, subject, body);
                    if (emailResult.Success)
                        notified++;
                    else
                        _logger.LogError("CancellationEmailFailed", $"Failed notifying {user.Email}: {emailResult.Message}");
                }
            }

            _logger.LogInfo("SessionCancelled", $"SessionId={session.SessionId}, CancelledBookings={activeBookings.Count}, NotifiedMembers={notified}");
            return (true, $"Session {session.SessionId} cancelled. {activeBookings.Count} booking(s) cancelled, {notified} member(s) notified.");
        }

        public (Trainer? Trainer, int SessionCount) GetBusiestTrainer()
        {
            var trainers = _trainerRepo.GetAll().ToDictionary(t => t.Id);
            var topGroup = _sessionRepo.GetAll()
                .Where(s => !s.IsCancelled)
                .GroupBy(s => s.TrainerId)
                .Select(g => new { TrainerId = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .FirstOrDefault();

            if (topGroup == null) return (null, 0);
            trainers.TryGetValue(topGroup.TrainerId, out var trainer);
            return (trainer, topGroup.Count);
        }

        public List<(string TrainerName, string Specialization, int SessionCount, int TotalBookings)> GetTrainerStatistics()
        {
            var sessions = _sessionRepo.GetAll().Where(s => !s.IsCancelled).ToList();
            return _trainerRepo.GetAll()
                .Select(t =>
                {
                    var trainerSessions = sessions.Where(s => s.TrainerId == t.Id).ToList();
                    return (t.FullName, t.Specialization, trainerSessions.Count, trainerSessions.Sum(s => s.OccupiedSpots));
                })
                .OrderByDescending(x => x.Item3)
                .ToList();
        }
    }
}
