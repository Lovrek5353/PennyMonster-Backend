using FluentValidation;
using PennyMonster.Data;
using PennyMonster.DTOs;

namespace PennyMonster.Validators
{
    public class CategoryCreateDtoValidator : AbstractValidator<CategoryCreateDto>
    {
        private readonly PennyMonsterContext _context;
        public CategoryCreateDtoValidator(PennyMonsterContext context)
        {
            _context = context;
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Category name is required.")
                .MaximumLength(50).WithMessage("Category name cannot exceed 50 characters.");
            RuleFor(x => x.Description)
                .NotEmpty().WithMessage("Please provide a short description for this category.")
                .MaximumLength(200).WithMessage("Description cannot exceed 200 characters.");
            RuleFor(x => x.Color)
                .NotEmpty().WithMessage("Category color is required.");
        }
    }
}
