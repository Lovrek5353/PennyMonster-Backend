using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.EntityFrameworkCore;
using PennyMonster.Data;
using PennyMonster.DTOs;
using PennyMonster.Enums;
using PennyMonster.Models;
using PennyMonster.Services;

namespace PennyMonsterTest
{
    public class TransactionServiceTests
    {
        private DbContextOptions<PennyMonsterContext> CreateOptions()
            => new DbContextOptionsBuilder<PennyMonsterContext>().Options;

        [Fact]
        public async Task CreateTransactionAsync_ShouldUpdateTabBalance_WhenTabIdIsProvided()
        {
            var userId = Guid.NewGuid();
            var tabId = Guid.NewGuid();
            var initialAmount = 1000m;
            var transactionAmount = 200m;

            var tab = new Tab(userId, "Credit Card", initialAmount, DateTime.UtcNow.AddMonths(1))
            {
                Id = tabId
            };

            var mockContext = new Mock<PennyMonsterContext>(CreateOptions());

            mockContext.Setup(c => c.Tabs).ReturnsDbSet(new List<Tab> { tab });
            mockContext.Setup(c => c.Transactions).ReturnsDbSet(new List<Transaction>());

            var mockLogger = new Mock<ILogger<TransactionService>>();
            var service = new TransactionService(mockContext.Object, mockLogger.Object);


            var createDto = new TransactionCreateDto
            {
                UserId = userId,
                Amount = transactionAmount,
                Description = "Payment",
                TabId = tabId,
                TransactionType = TransactionType.Withdrawal,
                Date = DateTime.UtcNow
            };

            await service.CreateTransactionAsync(userId, createDto);

            Assert.Equal(800m, tab.OutstandingBalance);

            mockContext.Verify(m => m.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task DeleteTransactionAsync_ShouldRevertTabBalance_WhenTransactionExists()
        {
            var userId = Guid.NewGuid();
            var tabId = Guid.NewGuid();
            var transactionId = Guid.NewGuid();
            var amount = 150m;

            var tab = new Tab(userId, "Loan", 1000m, DateTime.UtcNow.AddMonths(1)) { Id = tabId };
            tab.ApplyPayment(amount);

            var transaction = new Transaction
            {
                Id = transactionId,
                UserId = userId,
                TabId = tabId,
                Amount = amount,
                Description = "Loan Payment",
                Date = DateTime.UtcNow
            };

            var mockContext = new Mock<PennyMonsterContext>(CreateOptions());
            mockContext.Setup(c => c.Transactions).ReturnsDbSet(new List<Transaction> { transaction });

            mockContext.Setup(c => c.Tabs.FindAsync(tabId)).ReturnsAsync(tab);

            var mockLogger = new Mock<ILogger<TransactionService>>();
            var service = new TransactionService(mockContext.Object, mockLogger.Object);

            var result = await service.DeleteTransactionAsync(userId, transactionId);

            Assert.True(result);

            Assert.Equal(1000m, tab.OutstandingBalance);
            mockContext.Verify(m => m.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task UpdateTransactionAsync_ShouldReturnNull_WhenUserDoesNotOwnTransaction()
        {
            var ownerId = Guid.NewGuid();
            var hackerId = Guid.NewGuid();
            var transactionId = Guid.NewGuid();

            var transaction = new Transaction
            {
                Id = transactionId,
                UserId = ownerId,
                Amount = 100m,
                Date = DateTime.UtcNow,
                Description = "Grocery",
            };

            var mockContext = new Mock<PennyMonsterContext>(CreateOptions());
            mockContext.Setup(c => c.Transactions).ReturnsDbSet(new List<Transaction> { transaction });

            var mockLogger = new Mock<ILogger<TransactionService>>();
            var service = new TransactionService(mockContext.Object, mockLogger.Object);

            var updateDto = new TransactionUpdateDto { Amount = 500m };

            var result = await service.UpdateTransactionAsync(hackerId, transactionId, updateDto);

            Assert.Null(result);
            mockLogger.Verify(
                x => x.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("Update failed")),
                    It.IsAny<Exception>(),
                    It.Is<Func<It.IsAnyType, Exception?, string>>((v, t) => true)),
                Times.Once);
        }
    }
}