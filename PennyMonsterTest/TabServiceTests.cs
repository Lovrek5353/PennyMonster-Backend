using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.EntityFrameworkCore;
using PennyMonster.Data;
using PennyMonster.DTOs;
using PennyMonster.Enums;
using PennyMonster.Exceptions;
using PennyMonster.Models;
using PennyMonster.Services;

namespace PennyMonster_Test
{
    public class TabServiceTests
    {
        [Fact]
        public async Task ProcessOverdueTabsAsync_ShouldOnlyUpdateActiveTabs()
        {
            var today = DateTime.UtcNow;

            var testData = new List<Tab>
            {
                new Tab(TabStatus.Active, today.AddDays(-1)),
                new Tab(TabStatus.Closed, today.AddDays(-5))
            };

            var options = new DbContextOptionsBuilder<PennyMonsterContext>().Options;
            var mockContext = new Mock<PennyMonsterContext>(options);
            mockContext.Setup(x => x.Tabs).ReturnsDbSet(testData);

            var mockLogger = new Mock<ILogger<TabService>>();
            var service = new TabService(mockContext.Object, mockLogger.Object);

            await service.ProcessOverdueTabsAsync();

            Assert.Equal(TabStatus.Overdue, testData[0].Status);
            Assert.Equal(TabStatus.Closed, testData[1].Status);
            mockContext.Verify(m => m.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once());
        }

        [Fact]
        public async Task CreateTabAsync_ShouldAddTabAndReturnDto()
        {
            var options = new DbContextOptionsBuilder<PennyMonsterContext>().Options;
            var mockContext = new Mock<PennyMonsterContext>(options);

            var mockLogger = new Mock<ILogger<TabService>>();

            var mockDbSet = new Mock<DbSet<Tab>>();
            mockContext.Setup(c => c.Tabs).Returns(mockDbSet.Object);

            var service = new TabService(mockContext.Object, mockLogger.Object);

            var userId = Guid.NewGuid();
            var createDto = new TabCreateDto
            {
                UserId = userId,
                Name = "Emergency Fund",
                InitialAmount = 1000m,
                DueDate = DateTime.UtcNow.AddYears(1)
            };

            var result = await service.CreateTabAsync(userId, createDto);

            Assert.NotNull(result);
            Assert.Equal("Emergency Fund", result.Name);
            Assert.Equal(1000m, result.InitialAmount);

            mockDbSet.Verify(m => m.Add(It.IsAny<Tab>()), Times.Once);
            mockContext.Verify(m => m.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task DeleteTabAsync_ShouldReturnTrue_WhenTabExistsAndBelongsToUser()
        {
            var userId = Guid.NewGuid();
            var tabId = Guid.NewGuid();
            var existingTab = new Tab(userId, "Old Loan", 500m, DateTime.UtcNow.AddMonths(1)) { Id = tabId };

            var options = new DbContextOptionsBuilder<PennyMonsterContext>().Options;
            var mockContext = new Mock<PennyMonsterContext>(options);
            mockContext.Setup(c => c.Tabs).ReturnsDbSet(new List<Tab> { existingTab });

            var mockLogger = new Mock<ILogger<TabService>>();
            var service = new TabService(mockContext.Object, mockLogger.Object);

            var result = await service.DeleteTabAsync(userId, tabId);

            Assert.True(result);
            mockContext.Verify(m => m.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task DeleteTabAsync_ShouldReturnFalse_WhenTabDoesNotExistOrBelongsToAnotherUser()
        {
            var activeUserId = Guid.NewGuid();
            var maliciousUserId = Guid.NewGuid();
            var tabId = Guid.NewGuid();

            var existingTab = new Tab(activeUserId, "Secret Loan", 500m, DateTime.UtcNow.AddMonths(1)) { Id = tabId };

            var options = new DbContextOptionsBuilder<PennyMonsterContext>().Options;
            var mockContext = new Mock<PennyMonsterContext>(options);
            mockContext.Setup(c => c.Tabs).ReturnsDbSet(new List<Tab> { existingTab });

            var mockLogger = new Mock<ILogger<TabService>>();
            var service = new TabService(mockContext.Object, mockLogger.Object);

            var result = await service.DeleteTabAsync(maliciousUserId, tabId);

            Assert.False(result);
            mockContext.Verify(m => m.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateTabStatusAsync_ShouldChangeStatusAndSave_WhenValid()
        {
            var userId = Guid.NewGuid();
            var tabId = Guid.NewGuid();
            var tab = new Tab(userId, "Active Loan", 500m, DateTime.UtcNow.AddMonths(1)) { Id = tabId };

            var options = new DbContextOptionsBuilder<PennyMonsterContext>().Options;
            var mockContext = new Mock<PennyMonsterContext>(options);
            mockContext.Setup(c => c.Tabs).ReturnsDbSet(new List<Tab> { tab });

            var mockLogger = new Mock<ILogger<TabService>>();
            var service = new TabService(mockContext.Object, mockLogger.Object);

            var result = await service.UpdateTabStatusAsync(userId, tabId, TabStatus.Frozen);

            Assert.True(result);
            Assert.Equal(TabStatus.Frozen, tab.Status);
            mockContext.Verify(m => m.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task UpdateTabStatusAsync_ShouldThrowBusinessRuleException_WhenTransitionIsInvalid()
        {
            var userId = Guid.NewGuid();
            var tabId = Guid.NewGuid();
            var tab = new Tab(userId, "Active Loan", 500m, DateTime.UtcNow.AddMonths(1)) { Id = tabId };

            var options = new DbContextOptionsBuilder<PennyMonsterContext>().Options;
            var mockContext = new Mock<PennyMonsterContext>(options);
            mockContext.Setup(c => c.Tabs).ReturnsDbSet(new List<Tab> { tab });

            var mockLogger = new Mock<ILogger<TabService>>();
            var service = new TabService(mockContext.Object, mockLogger.Object);

            await Assert.ThrowsAsync<BusinessRuleException>(() =>
                service.UpdateTabStatusAsync(userId, tabId, TabStatus.Defaulted));
        }
    }
}