using FluentValidation.TestHelper;
using Moq;
using Moq.EntityFrameworkCore;
using PennyMonster.Data;
using PennyMonster.DTOs;
using PennyMonster.Enums;
using PennyMonster.Models;
using PennyMonster.Validators;
using Microsoft.EntityFrameworkCore;

namespace PennyMonsterTest.Validators;

public class TransactionCreateDtoValidatorTests
{
    private readonly Mock<PennyMonsterContext> _mockContext;
    private readonly TransactionCreateDtoValidator _validator;

    public TransactionCreateDtoValidatorTests()
    {
        var options = new DbContextOptionsBuilder<PennyMonsterContext>().Options;
        _mockContext = new Mock<PennyMonsterContext>(options);

        _validator = new TransactionCreateDtoValidator(_mockContext.Object);
    }

    [Fact]
    public async Task Should_Have_Error_When_Amount_Is_Zero()
    {
        var dto = new TransactionCreateDto
        {
            UserId = Guid.NewGuid(),
            Amount = 0, 
            Date = DateTime.UtcNow,
            Description = "Valid Description"
        };

        var result = await _validator.TestValidateAsync(dto);

        result.ShouldHaveValidationErrorFor(x => x.Amount)
              .WithErrorMessage("Amount must be greater than zero. (Even PennyMonster can't process a $0 transaction!)");
    }

    [Fact]
    public async Task Should_Have_Error_When_Description_Is_Empty()
    {
        var dto = new TransactionCreateDto
        {
            UserId = Guid.NewGuid(),
            Amount = 10,
            Date = DateTime.UtcNow,
            Description = ""
        };

        var result = await _validator.TestValidateAsync(dto);

        result.ShouldHaveValidationErrorFor(x => x.Description)
              .WithErrorMessage("Please provide a short description for this transaction.");
    }

    [Fact]
    public async Task Should_Have_Error_When_Description_Is_Too_Long()
    {
        var dto = new TransactionCreateDto
        {
            UserId = Guid.NewGuid(),
            Amount = 10,
            Date = DateTime.UtcNow,
            Description = new string('A', 101) 
        };

        var result = await _validator.TestValidateAsync(dto);

        result.ShouldHaveValidationErrorFor(x => x.Description)
              .WithErrorMessage("Description is too long. Keep it under 100 characters.");
    }

    [Fact]
    public async Task Should_Have_Error_When_Date_Is_In_Future()
    {
        var dto = new TransactionCreateDto
        {
            UserId = Guid.NewGuid(),
            Amount = 10,
            Date = DateTime.UtcNow.AddDays(5),
            Description = "Future Buy"
        };

        var result = await _validator.TestValidateAsync(dto);

        result.ShouldHaveValidationErrorFor(x => x.Date)
              .WithErrorMessage("Transaction date cannot be in the future.");
    }

    [Fact]
    public async Task Should_Have_Error_When_Category_Belongs_To_Other_User()
    {
        var myUserId = Guid.NewGuid();
        var someoneElseUserId = Guid.NewGuid();
        var categoryId = Guid.NewGuid();

        var categories = new List<Category>
        {
            new Category { Id = categoryId, UserId = someoneElseUserId, Name = "Not Mine", Description = "Food related expenses", Color="red"  }
        };
        _mockContext.Setup(c => c.Categories).ReturnsDbSet(categories);

        var dto = new TransactionCreateDto
        {
            UserId = myUserId,
            CategoryId = categoryId,
            Amount = 10,
            Description = "Stealing Category",
            Date = DateTime.UtcNow
        };

        var result = await _validator.TestValidateAsync(dto);

        result.ShouldHaveValidationErrorFor(x => x.CategoryId)
              .WithErrorMessage("The selected category does not exist or does not belong to you.");
    }

    [Fact]
    public async Task Should_Not_Have_Error_When_Dto_Is_Perfect()
    {
        var userId = Guid.NewGuid();
        var categoryId = Guid.NewGuid();

        var categories = new List<Category>
        {
            new Category { Id = categoryId, UserId = userId, Name = "Food", Description = "Food related expenses", Color="red" }
        };
        _mockContext.Setup(c => c.Categories).ReturnsDbSet(categories);

        var dto = new TransactionCreateDto
        {
            UserId = userId,
            Amount = 15.50m,
            Description = "Lunch at Work",
            Date = DateTime.UtcNow,
            CategoryId = categoryId,
            TransactionType = TransactionType.Withdrawal
        };

        var result = await _validator.TestValidateAsync(dto);

        result.ShouldNotHaveAnyValidationErrors();
    }
}