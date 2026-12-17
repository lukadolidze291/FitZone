using Fitness.Core.Models;

namespace Fitness.Core.Interfaces
{
    public interface IMembershipService
    {
        List<Membership> GetAvailablePlans();
        Membership? GetMemberMembership(int memberId);
        (bool Success, string Message, Membership? Membership) PurchaseOrRenew(int memberId, string planType, int validityDays = 30);
        int SendExpiringReminders(int daysBeforeExpiry = 3);
    }

    public interface ITrainerService
    {
        List<Trainer> GetAllTrainers();
        Trainer? GetTrainerById(int trainerId);
        (bool Success, string Message) AddTrainer(string fullName, string specialization, string email);
        (bool Success, string Message) EditTrainer(int trainerId, string fullName, string specialization, string email);
    }

    public interface IScheduleService
    {
        List<WorkoutSession> GetAllSessions();
        List<WorkoutSession> SearchAvailableSessions(DateOnly? date = null, string? workoutType = null, int? trainerId = null);
        (bool Success, string Message, WorkoutSession? Session) CreateSession(int trainerId, string workoutType, DateTime startDateTime, int durationMinutes, int capacity);
        (bool Success, string Message) CancelSession(string sessionId);
        (Trainer? Trainer, int SessionCount) GetBusiestTrainer();
        List<(string TrainerName, string Specialization, int SessionCount, int TotalBookings)> GetTrainerStatistics();
    }

    public interface IBookingService
    {
        List<Booking> GetMemberBookings(int memberId);
        List<WaitingListEntry> GetMemberWaitingList(int memberId);
        (bool Success, string Message) BookSession(int memberId, string sessionId);
        (bool Success, string Message) CancelBooking(int memberId, string bookingId);
        int SendUpcomingWorkoutReminders(int hoursAhead = 24);
    }

    public interface IVisitService
    {
        List<Visit> GetMemberVisits(int memberId);
        List<Visit> GetAllVisits();
        (bool Success, string Message) RegisterVisit(int memberId);
    }
}
