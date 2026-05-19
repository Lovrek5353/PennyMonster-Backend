using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using PennyMonster.Controllers;
using PennyMonster.DTOs;
using PennyMonster.Enums;
using PennyMonster.Services;
using Xunit;

namespace PennyMonsterTest.Controllers
{
    public class TransactionsControllerTests
    {
        private readonly Mock<ITransactionService> _mockTransactionService;
        private readonly Mock<IUserService> _mockUserService;
        private readonly Mock<ILogger<TransactionsController>> _mockLogger;
        private readonly TransactionsController _controller;

        public TransactionsControllerTests()
        {
            _mockTransactionService = new Mock<ITransactionService>();
            _mockUserService = new Mock<IUserService>();
            _mockLogger = new Mock<ILogger<TransactionsController>>();

            _controller = new TransactionsController(
                _mockTransactionService.Object,
                _mockUserService.Object,
                _mockLogger.Object);

            var httpContext = new DefaultHttpContext();

            httpContext.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("127.0.0.1");

            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            };
        }

        [Fact]
        public async Task GetTransactions_ShouldReturnOk_WithPaginationMetadata()
        {
            var userId = Guid.NewGuid();
            var items = new List<TransactionDto> { new TransactionDto { Amount = 50 } };
            int totalCount = 1;

            _mockUserService.Setup(s => s.GetUserIdAsync()).ReturnsAsync(userId);
            _mockTransactionService.Setup(s => s.GetTransactionsAsync(
                userId, 1, 20, null, null, null, null, null, null))
                .ReturnsAsync((items, totalCount));

            var result = await _controller.GetTransactions(page: 1, pageSize: 20);

            var okResult = Assert.IsType<OkObjectResult>(result);

            var value = okResult.Value;

            var totalCountProp = value?.GetType().GetProperty("TotalCount")?.GetValue(value, null);
            var totalPagesProp = value?.GetType().GetProperty("TotalPages")?.GetValue(value, null);

            Assert.Equal(1, totalCountProp);
            Assert.Equal(1, totalPagesProp);
        }

        [Fact]
        public async Task Post_ShouldReturnBadRequest_WhenValidationFails()
        {
            var userId = Guid.NewGuid();
            _mockUserService.Setup(s => s.GetUserIdAsync()).ReturnsAsync(userId);

            var dto = new TransactionCreateDto { Amount = -10, Description = "", Date = DateTime.UtcNow, UserId = userId };

            var mockValidator = new Mock<IValidator<TransactionCreateDto>>();
            var validationFailures = new List<ValidationFailure>
            {
                new ValidationFailure("Amount", "Amount must be positive")
            };
            mockValidator.Setup(v => v.ValidateAsync(dto, default))
                         .ReturnsAsync(new ValidationResult(validationFailures));

            var result = await _controller.Post(dto, mockValidator.Object);

            var badRequest = Assert.IsType<BadRequestObjectResult>(result);
            var errors = Assert.IsAssignableFrom<IEnumerable<string>>(badRequest.Value);
            Assert.Contains("Amount must be positive", errors);
        }

        [Fact]
        public async Task Post_ShouldReturnOk_WhenValid()
        {
            var userId = Guid.NewGuid();
            _mockUserService.Setup(s => s.GetUserIdAsync()).ReturnsAsync(userId);

            var dto = new TransactionCreateDto { Amount = 100, Description = "Valid", Date = DateTime.UtcNow, UserId = userId };
            var expectedResult = new TransactionDto { Id = Guid.NewGuid(), Amount = 100 };

            var mockValidator = new Mock<IValidator<TransactionCreateDto>>();
            mockValidator.Setup(v => v.ValidateAsync(dto, default))
                         .ReturnsAsync(new ValidationResult());

            _mockTransactionService.Setup(s => s.CreateTransactionAsync(userId, dto))
                                   .ReturnsAsync(expectedResult);

            var result = await _controller.Post(dto, mockValidator.Object);

            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.Equal(expectedResult, okResult.Value);
        }

        [Fact]
        public async Task DeleteTransaction_ShouldReturnNoContent_WhenSuccessful()
        {
            var userId = Guid.NewGuid();
            var transactionId = Guid.NewGuid();

            _mockUserService.Setup(s => s.GetUserIdAsync()).ReturnsAsync(userId);
            _mockTransactionService.Setup(s => s.DeleteTransactionAsync(userId, transactionId))
                                   .ReturnsAsync(true);

            var result = await _controller.DeleteTransaction(transactionId);

            Assert.IsType<NoContentResult>(result);
        }

        [Fact]
        public async Task UpdateTransaction_ShouldReturnNotFound_WhenTransactionMissing()
        {
            var userId = Guid.NewGuid();
            var transactionId = Guid.NewGuid();
            var dto = new TransactionUpdateDto { Amount = 50 };

            _mockUserService.Setup(s => s.GetUserIdAsync()).ReturnsAsync(userId);
            _mockTransactionService.Setup(s => s.UpdateTransactionAsync(userId, transactionId, dto))
                                   .ReturnsAsync((TransactionDto?)null);

            var result = await _controller.UpdateTransaction(transactionId, dto);

            Assert.IsType<NotFoundObjectResult>(result);
        }
    }
}