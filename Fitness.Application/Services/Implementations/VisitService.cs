using Fitness.Core.Interfaces;
using Fitness.Core.Models;

namespace Fitness.Application.Services.Implementations
{
    public class VisitService : IVisitService
    {
        private readonly IVisitRepository _visitRepo;
        private readonly IMembershipRepository _membershipRepo;
        private readonly ILoggerService _logger;

        public VisitService(
            IVisitRepository visitRepo,
            IMembershipRepository membershipRepo,
            ILoggerService logger)
        {
            _visitRepo = visitRepo;
            _membershipRepo = membershipRepo;
            _logger = logger;
        }

        public List<Visit> GetMemberVisits(int memberId) =>
            _visitRepo.GetAll()
                .Where(v => v.MemberId == memberId)
                .OrderByDescending(v => v.VisitedAt)
                .ToList();

        public List<Visit> GetAllVisits() =>
            _visitRepo.GetAll().OrderByDescending(v => v.VisitedAt).ToList();

        public (bool Success, string Message) RegisterVisit(int memberId)
        {
            var membership = _membershipRepo.GetByMemberId(memberId);
            if (membership == null)
            {
                _logger.LogWarning("VisitDenied", $"MemberId={memberId} has no membership.");
                return (false, "Access denied: You do not have an active membership.");
            }

            DateOnly today = DateOnly.FromDateTime(DateTime.Today);
            if (!membership.RegisterVisit(today))
            {
                _logger.LogWarning("VisitDenied", $"MemberId={memberId}, MembershipId={membership.MembershipId} expired or out of visits.");
                return (false, "Access denied: Membership is expired or has 0 remaining visits.");
            }

            _membershipRepo.Save(membership);

            var visit = new Visit
            {
                VisitId = _visitRepo.GenerateNextId(),
                MemberId = memberId,
                VisitedAt = DateTime.Now
            };
            _visitRepo.Add(visit);

            string remainingText = membership.RemainingVisits.HasValue
                ? $"{membership.RemainingVisits.Value} visit(s) remaining"
                : "Unlimited visits";

            _logger.LogInfo("VisitRegistered", $"VisitId={visit.VisitId}, MemberId={memberId}, MembershipId={membership.MembershipId}, {remainingText}");
            return (true, $"Welcome to FitZone! Visit {visit.VisitId} registered ({remainingText}).");
        }
    }
}
