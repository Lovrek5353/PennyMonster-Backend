using FluentValidation.TestHelper;
using Microsoft.EntityFrameworkCore;
using Moq;
using PennyMonster.Data;
using PennyMonster.DTOs;
using PennyMonster.Validators;
using Xunit;

namespace PennyMonsterTest.Validators
{
    public class TabCreateDtoValidatorTests
    {
        private readonly Mock<PennyMonsterContext> _mockContext;
        private readonly TabCreateDtoValidator _validator;

        public TabCreateDtoValidatorTests()
        {
            // Setup the Mock Context
            var options = new DbContextOptionsBuilder<PennyMonsterContext>().Options;
            _mockContext = new Mock<PennyMonsterContext>(options);

            // Initialize the validator
            _validator = new TabCreateDtoValidator(_mockContext.Object);
        }

        [Fact]
        public void Should_Have_Error_When_Name_Is_Empty()
        {
            var dto = new TabCreateDto { UserId = Guid.NewGuid(), Name = "" };
            var result = _validator.TestValidate(dto);
            result.ShouldHaveValidationErrorFor(x => x.Name)
                  .WithErrorMessage("Tab name is required.");
        }

        [Fact]
        public void Should_Have_Error_When_Name_Is_Too_Long()
        {
            var dto = new TabCreateDto { UserId = Guid.NewGuid(), Name = new string('A', 51) };
            var result = _validator.TestValidate(dto);
            result.ShouldHaveValidationErrorFor(x => x.Name)
                  .WithErrorMessage("Tab name cannot exceed 50 characters.");
        }

        [Fact]
        public void Should_Have_Error_When_Description_Is_Empty()
        {
            var dto = new TabCreateDto { UserId = Guid.NewGuid(), Description = "" };
            var result = _validator.TestValidate(dto);
            result.ShouldHaveValidationErrorFor(x => x.Description)
                  .WithErrorMessage("Please provide a short description for this tab.");
        }

        [Fact]
        public void Should_Have_Error_When_Description_Is_Too_Long()
        {
            var dto = new TabCreateDto { UserId = Guid.NewGuid(), Description = new string('A', 201) };
            var result = _validator.TestValidate(dto);
            result.ShouldHaveValidationErrorFor(x => x.Description)
                  .WithErrorMessage("Description cannot exceed 200 characters.");
        }

        [Fact]
        public void Should_Have_Error_When_DueDate_Is_In_Past_Or_Present()
        {
            var dto = new TabCreateDto { UserId = Guid.NewGuid(), DueDate = DateTime.UtcNow };
            var result = _validator.TestValidate(dto);
            result.ShouldHaveValidationErrorFor(x => x.DueDate)
                  .WithErrorMessage("Due date must be at least 1 day in the future.");
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-50)]
        public void Should_Have_Error_When_InitialAmount_Is_Zero_Or_Negative(decimal amount)
        {
            var dto = new TabCreateDto { UserId = Guid.NewGuid(), InitialAmount = amount };
            var result = _validator.TestValidate(dto);
            result.ShouldHaveValidationErrorFor(x => x.InitialAmount)
                  .WithErrorMessage("Initial amount must be greater than zero.");
        }

        [Fact]
        public void Should_Have_Error_When_InterestRate_Is_Negative()
        {
            var dto = new TabCreateDto { UserId = Guid.NewGuid(), InterestRate = -1 };
            var result = _validator.TestValidate(dto);
            result.ShouldHaveValidationErrorFor(x => x.InterestRate)
                  .WithErrorMessage("Interest rate must be greater than or equal to zero.");
        }

        [Fact]
        public void Should_Have_Error_When_MonthlyPayment_Is_Negative()
        {
            var dto = new TabCreateDto { UserId = Guid.NewGuid(), MonthlyPayment = -10 };
            var result = _validator.TestValidate(dto);
            result.ShouldHaveValidationErrorFor(x => x.MonthlyPayment)
                  .WithErrorMessage("Monthly payment must be greater than or equal to zero.");
        }

        [Theory]
        [InlineData(0)]
        [InlineData(11)]
        public void Should_Have_Error_When_PriorityLevel_Is_Outside_Range(int priority)
        {
            var dto = new TabCreateDto { UserId = Guid.NewGuid(), PriorityLevel = priority };
            var result = _validator.TestValidate(dto);
            result.ShouldHaveValidationErrorFor(x => x.PriorityLevel)
                  .WithErrorMessage("Priority level must be between 1 and 10.");
        }

        [Fact]
        public void Should_Have_Error_When_StartDate_Is_Empty()
        {
            var dto = new TabCreateDto { UserId = Guid.NewGuid(), StartDate = default }; 
            var result = _validator.TestValidate(dto);
            result.ShouldHaveValidationErrorFor(x => x.StartDate)
                  .WithErrorMessage("Start date is required.");
        }

        [Fact]
        public void Should_Not_Have_Errors_When_Dto_Is_Valid()
        {
            var dto = new TabCreateDto
            {
                UserId = Guid.NewGuid(),
                Name = "Car Loan",
                Description = "Paying off the Honda",
                InitialAmount = 15000m,
                InterestRate = 4.5m,
                MonthlyPayment = 350m,
                PriorityLevel = 5,
                StartDate = DateTime.UtcNow,
                DueDate = DateTime.UtcNow.AddYears(2),
                BillingFrequency = PennyMonster.Enums.BillingFrequency.Monthly,
                Color = "#FF0000",
                Lender = "Chase Bank"
            };

            var result = _validator.TestValidate(dto);

            // This ensures NO validation rules failed
            result.ShouldNotHaveAnyValidationErrors();
        }
    }
}