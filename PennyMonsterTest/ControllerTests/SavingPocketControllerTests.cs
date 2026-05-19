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
    public class SavingPocketControllerTests
    {
        private readonly Mock<ISavingPocketService> _mockSavingPocketService;
        private readonly Mock<IUserService> _mockUserService;
        private readonly Mock<ILogger<SavingPocketController>> _mockLogger;
        private readonly SavingPocketController _controller;

        public SavingPocketControllerTests()
        {
            _mockSavingPocketService = new Mock<ISavingPocketService>();
            _mockUserService = new Mock<IUserService>();
            _mockLogger = new Mock<ILogger<SavingPocketController>>();

            _controller = new SavingPocketController(
                _mockSavingPocketService.Object,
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
        public async Task GetSavingPockets_ShouldReturnOk_WithPaginationMetadata()
        {
            var userId = Guid.NewGuid();
            var items = new List<SavingPocketDto> { new SavingPocketDto { Name = "Vacation" } };
            int totalCount = 1;

            _mockUserService.Setup(s => s.GetUserIdAsync()).ReturnsAsync(userId);
            _mockSavingPocketService.Setup(s => s.GetSavingPocketsAsync(
                userId, 1, 20, null, null, null, null))
                .ReturnsAsync((items, totalCount));

            var result = await _controller.GetSavingPockets(page: 1, pageSize: 20);

            var okResult = Assert.IsType<OkObjectResult>(result);

            var value = okResult.Value;
            var totalCountProp = value?.GetType().GetProperty("TotalCount")?.GetValue(value, null);
            var totalPagesProp = value?.GetType().GetProperty("TotalPages")?.GetValue(value, null);

            Assert.Equal(1, totalCountProp);
            Assert.Equal(1, totalPagesProp);
        }

        [Fact]
        public async Task CreateSavingPocket_ShouldReturnOk_WhenUserIsSynced()
        {
            var userId = Guid.NewGuid();
            var dto = new SavingPocketCreateDto { Name = "Emergency Fund", TargetAmount = 5000, TargetDate = DateTime.UtcNow.AddYears(1), UserId=userId};
            var expectedResult = new SavingPocketDto { Id = Guid.NewGuid(), Name = "Emergency Fund" };

            _mockUserService.Setup(s => s.GetUserIdAsync()).ReturnsAsync(userId);
            _mockSavingPocketService.Setup(s => s.CreateSavingPocketAsync(userId, dto))
                .ReturnsAsync(expectedResult);

            var result = await _controller.CreateSavingPocket(dto);

            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.Equal(expectedResult, okResult.Value);
        }

        [Fact]
        public async Task DeleteSavingPocket_ShouldReturnNoContent_WhenSuccessful()
        {
            var userId = Guid.NewGuid();
            var pocketId = Guid.NewGuid();

            _mockUserService.Setup(s => s.GetUserIdAsync()).ReturnsAsync(userId);
            _mockSavingPocketService.Setup(s => s.DeleteSavingPocketAsync(userId, pocketId))
                .ReturnsAsync(true);

            var result = await _controller.DeleteSavingPocket(pocketId);

            Assert.IsType<NoContentResult>(result);
        }

        [Fact]
        public async Task UpdateSavingPocket_ShouldReturnNotFound_WhenPocketMissing()
        {
            var userId = Guid.NewGuid();
            var pocketId = Guid.NewGuid();
            var dto = new SavingPocketUpdateDto { Name = "Renamed" };

            _mockUserService.Setup(s => s.GetUserIdAsync()).ReturnsAsync(userId);
            _mockSavingPocketService.Setup(s => s.UpdateSavingPocketAsync(userId, pocketId, dto))
                .ReturnsAsync((SavingPocketDto?)null); // Service returns null

            var result = await _controller.UpdateSavingPocket(pocketId, dto);

            var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
            Assert.Contains("permission denied", notFoundResult.Value?.ToString());
        }

        [Fact]
        public async Task GetSavingPocketById_ShouldReturnOk_WhenFound()
        {
            var userId = Guid.NewGuid();
            var pocketId = Guid.NewGuid();
            var expectedResult = new SavingPocketDto { Id = pocketId, Name = "Car Fund" };

            _mockUserService.Setup(s => s.GetUserIdAsync()).ReturnsAsync(userId);
            _mockSavingPocketService.Setup(s => s.GetSavingPocketByIdAsync(userId, pocketId))
                .ReturnsAsync(expectedResult);

            var result = await _controller.GetSavingPocketById(pocketId);

            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.Equal(expectedResult, okResult.Value);
        }

        [Fact]
        public async Task UpdateSavingPocketStatus_ShouldReturnNoContent_WhenSuccessful()
        {
            var userId = Guid.NewGuid();
            var pocketId = Guid.NewGuid();
            var newStatus = SavingPocketStatus.Paused;

            _mockUserService.Setup(s => s.GetUserIdAsync()).ReturnsAsync(userId);
            _mockSavingPocketService.Setup(s => s.UpdateSavingPocketStatusAsync(userId, pocketId, newStatus))
                .ReturnsAsync(true);

            var result = await _controller.UpdateSavingPocketStatus(pocketId, newStatus);

            Assert.IsType<NoContentResult>(result);
        }

        [Fact]
        public async Task AnyAction_ShouldReturnUnauthorized_WhenUserIdIsEmpty()
        {

            _mockUserService.Setup(s => s.GetUserIdAsync()).ReturnsAsync(Guid.Empty);

            var pocketId = Guid.NewGuid();

            var result = await _controller.DeleteSavingPocket(pocketId);

            var unauthorizedResult = Assert.IsType<UnauthorizedObjectResult>(result);
            Assert.Equal("User profile not synced.", unauthorizedResult.Value);

            _mockSavingPocketService.Verify(s => s.DeleteSavingPocketAsync(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
        }
    }
}