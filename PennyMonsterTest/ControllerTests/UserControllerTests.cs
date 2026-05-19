using Microsoft.AspNetCore.Mvc;
using Moq;
using PennyMonster.Controllers;
using PennyMonster.DTOs;
using PennyMonster.Services;
using Xunit;

namespace PennyMonsterTest.Controllers
{
    public class UsersControllerTests
    {
        private readonly Mock<IUserService> _mockUserService;
        private readonly UsersController _controller;

        public UsersControllerTests()
        {
            _mockUserService = new Mock<IUserService>();

            _controller = new UsersController(_mockUserService.Object);
        }

        [Fact]
        public async Task Sync_ShouldReturnOk_WithUserSyncDto()
        {
            var expectedDto = new UserSyncDto
            {
                InternalId = Guid.NewGuid(),
                ExternalId = "firebase-uid-123",
                Email = "tester@pennymonster.app",
                FullName = "Penny Test"
            };

            _mockUserService.Setup(s => s.SyncUserAsync())
                .ReturnsAsync(expectedDto);

            var result = await _controller.Sync();

            var okResult = Assert.IsType<OkObjectResult>(result);
            var returnedDto = Assert.IsType<UserSyncDto>(okResult.Value);

            Assert.Equal(expectedDto.InternalId, returnedDto.InternalId);
            Assert.Equal(expectedDto.FullName, returnedDto.FullName);

            _mockUserService.Verify(s => s.SyncUserAsync(), Times.Once);
        }

        [Fact]
        public async Task Sync_ShouldPropagateException_WhenServiceFails()
        {
            _mockUserService.Setup(s => s.SyncUserAsync())
                .ThrowsAsync(new UnauthorizedAccessException("UID not found in token."));

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _controller.Sync());
        }
    }
}