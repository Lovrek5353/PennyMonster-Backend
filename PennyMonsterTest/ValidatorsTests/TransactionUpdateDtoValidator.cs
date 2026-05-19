using FluentValidation.TestHelper;
using Microsoft.EntityFrameworkCore;
using Moq;
using Moq.EntityFrameworkCore;
using PennyMonster.Data;
using PennyMonster.DTOs;
using PennyMonster.Enums;
using PennyMonster.Models;
using PennyMonster.Services;
using PennyMonster.Validators;

namespace PennyMonsterTest.Validators;

public class TransactionUpdateDtoValidatorTests
{
    private readonly Mock<PennyMonsterContext> _mockContext;
    private readonly Mock<IUserService> _mockUserService;
    private readonly TransactionUpdateDtoValidator _validator;

    public TransactionUpdateDtoValidatorTests()
    {
        var options = new DbContextOptionsBuilder<PennyMonsterContext>().Options;
        _mockContext = new Mock<PennyMonsterContext>(options);

        _mockUserService = new Mock<IUserService>();

        _validator = new TransactionUpdateDtoValidator(_mockContext.Object, _mockUserService.Object);
    }

    [Fact]
    public async Task Should_Have_Error_When_Amount_Is_Zero()
    {
        var dto = new TransactionUpdateDto
        {
            Amount = 0,
            Description = "Valid Description",
            Date = DateTime.UtcNow
        };

        var result = await _validator.TestValidateAsync(dto);

        result.ShouldHaveValidationErrorFor(x => x.Amount)
              .WithErrorMessage("Amount must be greater than zero. (Even PennyMonster can't process a $0 transaction!)");
    }

    [Fact]
    public async Task Should_Have_Error_When_Description_Is_Empty()
    {
        var dto = new TransactionUpdateDto
        {
            Amount = 10,
            Description = "",
            Date = DateTime.UtcNow
        };

        var result = await _validator.TestValidateAsync(dto);

        result.ShouldHaveValidationErrorFor(x => x.Description)
              .WithErrorMessage("Please provide a short description for this transaction.");
    }

    [Fact]
    public async Task Should_Have_Error_When_Date_Is_In_Future()
    {
        var dto = new TransactionUpdateDto
        {
            Amount = 10,
            Description = "Test",
            Date = DateTime.UtcNow.AddDays(5)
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

        _mockUserService.Setup(s => s.GetUserIdAsync()).ReturnsAsync(myUserId);

        var categories = new List<Category>
        {
            new Category { Id = categoryId, UserId = someoneElseUserId, Name = "Not Mine", Description = "Not Mine", Color="red" }
        };
        _mockContext.Setup(c => c.Categories).ReturnsDbSet(categories);

        var dto = new TransactionUpdateDto
        {
            CategoryId = categoryId,
            Amount = 10,
            Description = "Test",
            Date = DateTime.UtcNow
        };

        var result = await _validator.TestValidateAsync(dto);

        result.ShouldHaveValidationErrorFor(x => x.CategoryId)
              .WithErrorMessage("The selected category does not exist or does not belong to you.");
    }

    [Fact]
    public async Task Should_Not_Have_Error_When_Category_Is_Null()
    {
        var dto = new TransactionUpdateDto
        {
            CategoryId = null,
            Amount = 10,
            Description = "Test",
            Date = DateTime.UtcNow,
            TransactionType = TransactionType.Withdrawal
        };

        var result = await _validator.TestValidateAsync(dto);

        result.ShouldNotHaveValidationErrorFor(x => x.CategoryId);
    }

    [Fact]
    public async Task Should_Not_Have_Any_Errors_When_Dto_Is_Perfect()
    {
        var myUserId = Guid.NewGuid();
        var categoryId = Guid.NewGuid();

        _mockUserService.Setup(s => s.GetUserIdAsync()).ReturnsAsync(myUserId);

        var categories = new List<Category>
        {
            new Category { Id = categoryId, UserId = myUserId, Name = "My Category", Description = "My Category Description", Color = "blue" }
        };
        _mockContext.Setup(c => c.Categories).ReturnsDbSet(categories);

        var dto = new TransactionUpdateDto
        {
            Amount = 50.5m,
            Description = "Dinner",
            Date = DateTime.UtcNow,
            TransactionType = TransactionType.Withdrawal,
            CategoryId = categoryId
        };

        var result = await _validator.TestValidateAsync(dto);

        result.ShouldNotHaveAnyValidationErrors();
    }
}