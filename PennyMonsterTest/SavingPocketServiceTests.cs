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
    public class SavingPocketServiceTests
    {
        private DateTime FutureDate => DateTime.UtcNow.AddMonths(6);

        [Fact]
        public async Task CreateSavingPocketAsync_ShouldAddPocketAndReturnDto()
        {
            var options = new DbContextOptionsBuilder<PennyMonsterContext>().Options;
            var mockContext = new Mock<PennyMonsterContext>(options);
            var mockLogger = new Mock<ILogger<SavingPocketService>>();

            var mockDbSet = new Mock<DbSet<SavingPocket>>();
            mockContext.Setup(c => c.SavingPockets).Returns(mockDbSet.Object);

            var service = new SavingPocketService(mockContext.Object, mockLogger.Object);

            var userId = Guid.NewGuid();
            var createDto = new SavingPocketCreateDto
            {
                UserId = userId,
                Name = "Dream Car",
                TargetAmount = 25000m,
                TargetDate = FutureDate,
                StartDate = DateTime.UtcNow
            };

            var result = await service.CreateSavingPocketAsync(userId, createDto);

            Assert.NotNull(result);
            Assert.Equal("Dream Car", result.Name);
            Assert.Equal(25000m, result.TargetAmount);

            mockDbSet.Verify(m => m.Add(It.IsAny<SavingPocket>()), Times.Once);
            mockContext.Verify(m => m.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task DeleteSavingPocketAsync_ShouldReturnTrue_WhenPocketExistsAndBelongsToUser()
        {
            var userId = Guid.NewGuid();
            var pocketId = Guid.NewGuid();
            var existingPocket = new SavingPocket(userId, "Phone Fund", 1000m, FutureDate) { Id = pocketId };

            var options = new DbContextOptionsBuilder<PennyMonsterContext>().Options;
            var mockContext = new Mock<PennyMonsterContext>(options);
            mockContext.Setup(c => c.SavingPockets).ReturnsDbSet(new List<SavingPocket> { existingPocket });

            var mockLogger = new Mock<ILogger<SavingPocketService>>();
            var service = new SavingPocketService(mockContext.Object, mockLogger.Object);

            var result = await service.DeleteSavingPocketAsync(userId, pocketId);

            Assert.True(result);
            mockContext.Verify(m => m.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task DeleteSavingPocketAsync_ShouldReturnFalse_WhenAccessIsDenied()
        {
            var ownerId = Guid.NewGuid();
            var hackerId = Guid.NewGuid();
            var pocketId = Guid.NewGuid();

            var existingPocket = new SavingPocket(ownerId, "Private Fund", 5000m, FutureDate) { Id = pocketId };

            var options = new DbContextOptionsBuilder<PennyMonsterContext>().Options;
            var mockContext = new Mock<PennyMonsterContext>(options);
            mockContext.Setup(c => c.SavingPockets).ReturnsDbSet(new List<SavingPocket> { existingPocket });

            var mockLogger = new Mock<ILogger<SavingPocketService>>();
            var service = new SavingPocketService(mockContext.Object, mockLogger.Object);

            var result = await service.DeleteSavingPocketAsync(hackerId, pocketId);

            Assert.False(result);

            mockLogger.Verify(
                x => x.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("attempted to delete")),
                    It.IsAny<Exception>(),
                    It.Is<Func<It.IsAnyType, Exception?, string>>((v, t) => true)),
                Times.Once);
        }

        [Fact]
        public async Task UpdateSavingPocketStatusAsync_ShouldResumePausedPocket()
        {
            var userId = Guid.NewGuid();
            var pocketId = Guid.NewGuid();
            var pocket = new SavingPocket(userId, "Holiday", 2000m, FutureDate) { Id = pocketId };
            pocket.Pause();

            var options = new DbContextOptionsBuilder<PennyMonsterContext>().Options;
            var mockContext = new Mock<PennyMonsterContext>(options);
            mockContext.Setup(c => c.SavingPockets).ReturnsDbSet(new List<SavingPocket> { pocket });

            var mockLogger = new Mock<ILogger<SavingPocketService>>();
            var service = new SavingPocketService(mockContext.Object, mockLogger.Object);

            var result = await service.UpdateSavingPocketStatusAsync(userId, pocketId, SavingPocketStatus.Active);

            Assert.True(result);
            Assert.Equal(SavingPocketStatus.Active, pocket.SavingPocketStatus);
            mockContext.Verify(m => m.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task UpdateSavingPocketStatusAsync_ShouldThrowException_OnInvalidTransition()
        {
            var userId = Guid.NewGuid();
            var pocketId = Guid.NewGuid();

            var pocket = new SavingPocket(userId, "Holiday", 2000m, FutureDate) { Id = pocketId };

            var options = new DbContextOptionsBuilder<PennyMonsterContext>().Options;
            var mockContext = new Mock<PennyMonsterContext>(options);
            mockContext.Setup(c => c.SavingPockets).ReturnsDbSet(new List<SavingPocket> { pocket });

            var mockLogger = new Mock<ILogger<SavingPocketService>>();
            var service = new SavingPocketService(mockContext.Object, mockLogger.Object);

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.UpdateSavingPocketStatusAsync(userId, pocketId, SavingPocketStatus.Active));
        }
    }
}