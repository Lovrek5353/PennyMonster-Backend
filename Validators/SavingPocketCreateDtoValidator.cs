using FluentValidation;
using PennyMonster.Data;
using PennyMonster.DTOs;

namespace PennyMonster.Validators
{
    public class SavingPocketCreateDtoValidator : AbstractValidator<SavingPocketCreateDto>
    {
        private readonly PennyMonsterContext _context;

        public SavingPocketCreateDtoValidator(PennyMonsterContext context)
        {
            _context = context;
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Saving pocket name is required.")
                .MaximumLength(50).WithMessage("Saving pocket name cannot exceed 50 characters.");
            RuleFor(x => x.TargetAmount)
                .GreaterThan(0).WithMessage("Target amount must be greater than zero.");
            RuleFor(x => x.TargetDate)
                .Must(targetDate => targetDate > DateTime.UtcNow)
                .WithMessage("Target date must be in the future.");
            RuleFor(x => x.Description)
                .MaximumLength(200).WithMessage("Description cannot exceed 200 characters.");
             RuleFor(x => x.PriorityLevel)
                .InclusiveBetween(1, 10).WithMessage("Priority level must be between 1 and 10.");
             RuleFor(x => x.MonthlyPayment)
                .GreaterThanOrEqualTo(0).WithMessage("Monthly payment must be greater than or equal to zero.");
             RuleFor(x => x.UserId)
                .NotEmpty().WithMessage("User ID is required.")
                .Must(userId => _context.Users.Any(u => u.Id == userId))
                .WithMessage("User ID does not exist.");
        }
    }
}
