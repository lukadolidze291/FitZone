using Fitness.Core.Interfaces;
using Fitness.Core.Models;

namespace Fitness.Application.Services.Implementations
{
    public class MembershipService : IMembershipService
    {
        private readonly IMembershipRepository _membershipRepo;
        private readonly IUserRepository _userRepo;
        private readonly IEmailService _emailService;
        private readonly ILoggerService _logger;

        public MembershipService(
            IMembershipRepository membershipRepo,
            IUserRepository userRepo,
            IEmailService emailService,
            ILoggerService logger)
        {
            _membershipRepo = membershipRepo;
            _userRepo = userRepo;
            _emailService = emailService;
            _logger = logger;
        }

        public List<Membership> GetAvailablePlans()
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            return new List<Membership>
            {
                new BasicMembership(0, today, today.AddDays(30)) { MembershipId = "PLAN-BASIC" },
                new PremiumMembership(0, today, today.AddDays(30)) { MembershipId = "PLAN-PREMIUM" }
            };
        }

        public Membership? GetMemberMembership(int memberId) =>
            _membershipRepo.GetByMemberId(memberId);

        public (bool Success, string Message, Membership? Membership) PurchaseOrRenew(int memberId, string planType, int validityDays = 30)
        {
            var user = _userRepo.GetAll().FirstOrDefault(u => u.Id == memberId);
            if (user == null)
            {
                _logger.LogWarning("MembershipPurchaseFailed", $"Unknown MemberId {memberId}");
                return (false, "Member not found.", null);
            }

            DateOnly today = DateOnly.FromDateTime(DateTime.Today);
            var existing = _membershipRepo.GetByMemberId(memberId);

            bool isPremium = string.Equals(planType.Trim(), "Premium", StringComparison.OrdinalIgnoreCase);
            bool isBasic = string.Equals(planType.Trim(), "Basic", StringComparison.OrdinalIgnoreCase);

            if (!isPremium && !isBasic)
            {
                return (false, "Invalid plan type. Choose 'Basic' or 'Premium'.", null);
            }

            Membership membership;
            if (existing != null && string.Equals(existing.Type, isPremium ? "Premium" : "Basic", StringComparison.OrdinalIgnoreCase))
            {
                DateOnly baseDate = existing.EndDate >= today ? existing.EndDate.AddDays(1) : today;
                existing.Renew(baseDate, validityDays);
                membership = existing;
                _membershipRepo.Save(membership);
                _logger.LogInfo("MembershipRenewed", $"MemberId={memberId}, MembershipId={membership.MembershipId}, Type={membership.Type}, EndDate={membership.EndDate:yyyy-MM-dd}");
                return (true, $"Renewed {membership.Type} membership ({membership.MembershipId}) until {membership.EndDate:yyyy-MM-dd}. Price: {membership.GetPrice():C}.", membership);
            }

            string newId = _membershipRepo.GenerateNextId();
            membership = isPremium
                ? new PremiumMembership(memberId, today, today.AddDays(validityDays)) { MembershipId = newId }
                : new BasicMembership(memberId, today, today.AddDays(validityDays)) { MembershipId = newId };

            _membershipRepo.Save(membership);
            _logger.LogInfo("MembershipPurchased", $"MemberId={memberId}, MembershipId={membership.MembershipId}, Type={membership.Type}, EndDate={membership.EndDate:yyyy-MM-dd}");
            return (true, $"Purchased {membership.Type} membership ({membership.MembershipId}) valid {membership.StartDate:yyyy-MM-dd} to {membership.EndDate:yyyy-MM-dd}. Price: {membership.GetPrice():C}.", membership);
        }

        public int SendExpiringReminders(int daysBeforeExpiry = 3)
        {
            DateOnly targetDate = DateOnly.FromDateTime(DateTime.Today.AddDays(daysBeforeExpiry));
            var users = _userRepo.GetAll().ToDictionary(u => u.Id);
            var expiring = _membershipRepo.GetAll()
                .Where(m => m.Status == MembershipStatus.Active && m.EndDate == targetDate)
                .ToList();

            int sentCount = 0;
            foreach (var membership in expiring)
            {
                if (!users.TryGetValue(membership.MemberId, out var user)) continue;

                string subject = "FitZone Membership Expiration Reminder";
                string body = $"Hello {user.UserName},\n\nYour {membership.Type} membership ({membership.MembershipId}) will expire in {daysBeforeExpiry} days on {membership.EndDate:yyyy-MM-dd}.\nRenew soon to keep uninterrupted access to FitZone!\n\n— FitZone Team";

                var result = _emailService.SendEmail(user.Email, subject, body);
                if (result.Success)
                {
                    sentCount++;
                    _logger.LogInfo("ReminderSent", $"Expiration reminder sent to {user.Email} for {membership.MembershipId}");
                }
                else
                {
                    _logger.LogError("ReminderFailed", $"Failed sending expiration reminder to {user.Email}: {result.Message}");
                }
            }

            return sentCount;
        }
    }
}
