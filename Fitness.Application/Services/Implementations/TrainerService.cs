using Fitness.Core.Interfaces;
using Fitness.Core.Models;

namespace Fitness.Application.Services.Implementations
{
    public class TrainerService : ITrainerService
    {
        private readonly ITrainerRepository _trainerRepo;
        private readonly ILoggerService _logger;

        public TrainerService(ITrainerRepository trainerRepo, ILoggerService logger)
        {
            _trainerRepo = trainerRepo;
            _logger = logger;
        }

        public List<Trainer> GetAllTrainers() => _trainerRepo.GetAll();

        public Trainer? GetTrainerById(int trainerId) => _trainerRepo.GetById(trainerId);

        public (bool Success, string Message) AddTrainer(string fullName, string specialization, string email)
        {
            fullName = fullName.Trim();
            specialization = specialization.Trim();
            email = email.Trim();

            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(specialization))
                return (false, "Full name and specialization are required.");
            if (!email.Contains('@') || email.Contains(' '))
                return (false, "Please enter a valid email address.");
            if (fullName.Contains('|') || specialization.Contains('|') || email.Contains('|'))
                return (false, "The '|' character is not allowed.");

            var trainer = new Trainer
            {
                Id = _trainerRepo.GenerateNextId(),
                FullName = fullName,
                Specialization = specialization,
                Email = email
            };

            _trainerRepo.Add(trainer);
            _logger.LogInfo("TrainerAdded", $"TrainerId=T{trainer.Id:D2}, Name={trainer.FullName}, Specialization={trainer.Specialization}");
            return (true, $"Trainer {trainer.FullName} (T{trainer.Id:D2}) added.");
        }

        public (bool Success, string Message) EditTrainer(int trainerId, string fullName, string specialization, string email)
        {
            var trainer = _trainerRepo.GetById(trainerId);
            if (trainer == null)
                return (false, "Trainer not found.");

            fullName = fullName.Trim();
            specialization = specialization.Trim();
            email = email.Trim();

            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(specialization))
                return (false, "Full name and specialization are required.");
            if (!email.Contains('@') || email.Contains(' '))
                return (false, "Please enter a valid email address.");
            if (fullName.Contains('|') || specialization.Contains('|') || email.Contains('|'))
                return (false, "The '|' character is not allowed.");

            trainer.FullName = fullName;
            trainer.Specialization = specialization;
            trainer.Email = email;

            _trainerRepo.Update(trainer);
            _logger.LogInfo("TrainerUpdated", $"TrainerId=T{trainer.Id:D2}, Name={trainer.FullName}, Specialization={trainer.Specialization}");
            return (true, $"Trainer T{trainer.Id:D2} updated.");
        }
    }
}
