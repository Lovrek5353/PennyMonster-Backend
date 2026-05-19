using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.EntityFrameworkCore;
using PennyMonster.Data;
using PennyMonster.Models;
using PennyMonster.Services;
using System.Security.Claims;

namespace PennyMonsterTest
{
    public class UserServiceTests
    {
        private DbContextOptions<PennyMonsterContext> CreateOptions()
            => new DbContextOptionsBuilder<PennyMonsterContext>().Options;

        [Fact]
        public async Task SyncUserAsync_ShouldCreateNewUser_WhenUserDoesNotExist()
        {
            var firebaseUid = "firebase-123";
            var email = "test@pennymonster.com";

            var mockCurrentUserService = new Mock<ICurrentUserService>();
            mockCurrentUserService.Setup(s => s.FirebaseUid).Returns(firebaseUid);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Email, email),
                new Claim("given_name", "Penny"),
                new Claim("family_name", "Monster")
            };
            var identity = new ClaimsIdentity(claims, "TestAuth");
            var principal = new ClaimsPrincipal(identity);

            mockCurrentUserService.Setup(s => s.Principal).Returns(principal);

            var mockContext = new Mock<PennyMonsterContext>(CreateOptions());
            var mockDbSet = new Mock<DbSet<User>>();
            mockContext.Setup(c => c.Users).ReturnsDbSet(new List<User>());

            var mockLogger = new Mock<ILogger<UserService>>();
            var service = new UserService(mockContext.Object, mockCurrentUserService.Object, mockLogger.Object);

            var result = await service.SyncUserAsync();

            Assert.NotNull(result);
            Assert.Equal(email, result.Email);
            Assert.Equal("Penny Monster", result.FullName);

            mockContext.Verify(m => m.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task SyncUserAsync_ShouldUpdateExistingUser_WhenUserAlreadyExists()
        {
            var firebaseUid = "existing-uid";
            var existingUser = new User
            {
                Id = Guid.NewGuid(),
                FirebaseUid = firebaseUid,
                FirstName = "Old",
                LastName = "Name",
                Email = "test1@gmail.com",
                Username = "test1",
            };

            var mockCurrentUserService = new Mock<ICurrentUserService>();
            mockCurrentUserService.Setup(s => s.FirebaseUid).Returns(firebaseUid);

            var claims = new List<Claim> { new Claim("given_name", "Updated"), new Claim("family_name", "User") };
            mockCurrentUserService.Setup(s => s.Principal).Returns(new ClaimsPrincipal(new ClaimsIdentity(claims)));

            var mockContext = new Mock<PennyMonsterContext>(CreateOptions());
            mockContext.Setup(c => c.Users).ReturnsDbSet(new List<User> { existingUser });

            var mockLogger = new Mock<ILogger<UserService>>();
            var service = new UserService(mockContext.Object, mockCurrentUserService.Object, mockLogger.Object);

            var result = await service.SyncUserAsync();

            Assert.Equal("Updated User", result.FullName);
            Assert.Equal(existingUser.Id, result.InternalId);

            mockContext.Verify(m => m.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task SyncUserAsync_ShouldThrowUnauthorized_WhenUidIsMissing()
        {
            var mockCurrentUserService = new Mock<ICurrentUserService>();
            mockCurrentUserService.Setup(s => s.FirebaseUid).Returns(string.Empty); 

            var mockContext = new Mock<PennyMonsterContext>(CreateOptions());
            var mockLogger = new Mock<ILogger<UserService>>();
            var service = new UserService(mockContext.Object, mockCurrentUserService.Object, mockLogger.Object);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.SyncUserAsync());
        }
    }
}