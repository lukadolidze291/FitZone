namespace Fitness.Core.Models;

public abstract class Person
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

public sealed class Member : Person
{
    public Membership? Membership { get; set; }
}

public sealed class Trainer : Person
{
    public string Specialization { get; set; } = string.Empty;
}

public sealed class Manager : Person
{
}

public enum MembershipStatus
{
    Active,
    Expired
}

public abstract class Membership
{
    protected Membership(int memberId, DateOnly startDate, DateOnly endDate, int? remainingVisits)
    {
        MemberId = memberId;
        StartDate = startDate;
        EndDate = endDate;
        RemainingVisits = remainingVisits;
    }

    public string MembershipId { get; init; } = string.Empty;
    public int MemberId { get; init; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public int? RemainingVisits { get; private set; }
    public MembershipStatus Status => EndDate >= DateOnly.FromDateTime(DateTime.Today)
        ? MembershipStatus.Active
        : MembershipStatus.Expired;
    public abstract string Type { get; }
    public abstract decimal GetPrice();
    public abstract int? GetVisitLimit();
    public virtual bool CanBook(WorkoutSession session) => Status == MembershipStatus.Active;

    public bool CanEnter(DateOnly date) => date >= StartDate && date <= EndDate &&
        (RemainingVisits is null || RemainingVisits > 0);

    public bool RegisterVisit(DateOnly date)
    {
        if (!CanEnter(date)) return false;
        if (RemainingVisits.HasValue) RemainingVisits--;
        return true;
    }

    public void Renew(DateOnly startDate, int validityDays)
    {
        if (validityDays <= 0) throw new ArgumentOutOfRangeException(nameof(validityDays));
        StartDate = startDate;
        EndDate = startDate.AddDays(validityDays);
        RemainingVisits = GetVisitLimit();
    }

    public void RestoreRemainingVisits(int? visits) => RemainingVisits = visits;
}

public sealed class BasicMembership : Membership
{
    public BasicMembership(int memberId, DateOnly startDate, DateOnly endDate, int? remainingVisits = 6)
        : base(memberId, startDate, endDate, remainingVisits) { }

    public override string Type => "Basic";
    public override decimal GetPrice() => 50m;
    public override int? GetVisitLimit() => 6;
}

public sealed class PremiumMembership : Membership
{
    public PremiumMembership(int memberId, DateOnly startDate, DateOnly endDate)
        : base(memberId, startDate, endDate, null) { }

    public override string Type => "Premium";
    public override decimal GetPrice() => 100m;
    public override int? GetVisitLimit() => null;
}

public sealed class WorkoutSession
{
    private readonly HashSet<int> _memberIds = new();

    public string SessionId { get; init; } = string.Empty;
    public int TrainerId { get; set; }
    public string WorkoutType { get; set; } = string.Empty;
    public DateTime StartDateTime { get; set; }
    public int DurationMinutes { get; set; }
    public int Capacity { get; set; }
    public bool IsCancelled { get; private set; }
    public int OccupiedSpots => _memberIds.Count;
    public int AvailableSpots => Math.Max(0, Capacity - OccupiedSpots);
    public IReadOnlyCollection<int> MemberIds => _memberIds;

    public bool AddMember(int memberId)
    {
        if (IsCancelled || AvailableSpots <= 0 || !_memberIds.Add(memberId)) return false;
        return true;
    }

    public bool RemoveMember(int memberId) => _memberIds.Remove(memberId);
    public bool HasMember(int memberId) => _memberIds.Contains(memberId);
    public bool Cancel() => !IsCancelled && SetCancelled();

    public void RestoreState(bool isCancelled, IEnumerable<int> memberIds)
    {
        IsCancelled = isCancelled;
        _memberIds.Clear();
        foreach (int memberId in memberIds) _memberIds.Add(memberId);
    }

    private bool SetCancelled()
    {
        IsCancelled = true;
        return true;
    }
}

public enum BookingStatus
{
    Active,
    Cancelled,
    SessionCancelled
}

public sealed class Booking
{
    public string BookingId { get; init; } = string.Empty;
    public int MemberId { get; init; }
    public string SessionId { get; init; } = string.Empty;
    public DateTime BookedAt { get; init; }
    public BookingStatus Status { get; set; } = BookingStatus.Active;
}

public sealed class Visit
{
    public string VisitId { get; init; } = string.Empty;
    public int MemberId { get; init; }
    public DateTime VisitedAt { get; init; }
}

public sealed class WaitingListEntry
{
    public string EntryId { get; init; } = string.Empty;
    public int MemberId { get; init; }
    public string SessionId { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
}
