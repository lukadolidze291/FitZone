using Fitness.Core.Models;

namespace Fitness.Core.Interfaces
{
    public interface IMembershipRepository
    {
        List<Membership> GetAll();
        Membership? GetByMemberId(int memberId);
        Membership? GetById(string membershipId);
        void Save(Membership membership);
        string GenerateNextId();
    }

    public interface ITrainerRepository
    {
        List<Trainer> GetAll();
        Trainer? GetById(int trainerId);
        void Add(Trainer trainer);
        void Update(Trainer trainer);
        void Delete(int trainerId);
        int GenerateNextId();
    }

    public interface IWorkoutSessionRepository
    {
        List<WorkoutSession> GetAll();
        WorkoutSession? GetById(string sessionId);
        void Add(WorkoutSession session);
        void Update(WorkoutSession session);
        string GenerateNextId();
    }

    public interface IBookingRepository
    {
        List<Booking> GetAll();
        Booking? GetById(string bookingId);
        void Add(Booking booking);
        void Update(Booking booking);
        string GenerateNextId();
    }

    public interface IVisitRepository
    {
        List<Visit> GetAll();
        void Add(Visit visit);
        string GenerateNextId();
    }

    public interface IWaitingListRepository
    {
        List<WaitingListEntry> GetAll();
        void Add(WaitingListEntry entry);
        void Remove(string entryId);
        string GenerateNextId();
    }
}
