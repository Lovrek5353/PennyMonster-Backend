using FluentValidation;
using PennyMonster.Data;
using PennyMonster.DTOs;

namespace PennyMonster.Validators
{
    public class TabCreateDtoValidator : AbstractValidator<TabCreateDto>
    {
        private readonly PennyMonsterContext _context;

        public TabCreateDtoValidator(PennyMonsterContext context)
        {
            _context = context;
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Tab name is required.")
                .MaximumLength(50).WithMessage("Tab name cannot exceed 50 characters.");
            RuleFor(x => x.Description)
                .NotEmpty().WithMessage("Please provide a short description for this tab.")
                .MaximumLength(200).WithMessage("Description cannot exceed 200 characters.");
            RuleFor(x => x.DueDate)
                .Must(dueDate => dueDate >= DateTime.UtcNow.AddDays(1))
                .WithMessage("Due date must be at least 1 day in the future.");
            RuleFor(x => x.InitialAmount)
                .GreaterThan(0).WithMessage("Initial amount must be greater than zero.");
            RuleFor(x => x.InterestRate)
                .GreaterThanOrEqualTo(0).WithMessage("Interest rate must be greater than or equal to zero.");
            RuleFor(x => x.MonthlyPayment)
                .GreaterThanOrEqualTo(0).WithMessage("Monthly payment must be greater than or equal to zero.");
            RuleFor(x => x.PriorityLevel)
                .InclusiveBetween(1, 10).WithMessage("Priority level must be between 1 and 10.");
            RuleFor(x => x.StartDate)
                .NotEmpty().WithMessage("Start date is required.");
        }
    }
}
