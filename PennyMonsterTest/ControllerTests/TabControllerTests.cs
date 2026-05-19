using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using PennyMonster.Controllers;
using PennyMonster.DTOs;
using PennyMonster.Services;
using Xunit;

namespace PennyMonsterTest.Controllers
{
    public class TabControllerTests
    {
        private readonly Mock<ITabService> _mockTabService;
        private readonly Mock<IUserService> _mockUserService;
        private readonly Mock<ILogger<TabController>> _mockLogger;
        private readonly TabController _controller;

        public TabControllerTests()
        {
            _mockTabService = new Mock<ITabService>();
            _mockUserService = new Mock<IUserService>();
            _mockLogger = new Mock<ILogger<TabController>>();

            // Initialize controller with mocked dependencies
            _controller = new TabController(_mockTabService.Object, _mockUserService.Object, _mockLogger.Object);

            var httpContext = new DefaultHttpContext();
            // Simulate a fake IP address so the logger doesn't crash
            httpContext.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("127.0.0.1");

            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            };
        }

        [Fact]
        public async Task GetTabById_ShouldReturnOk_WhenTabExists()
        {
            // --- ARRANGE ---
            var userId = Guid.NewGuid();
            var tabId = Guid.NewGuid();
            var expectedTab = new TabDto { Id = tabId, Name = "Test Tab" };

            _mockUserService.Setup(s => s.GetUserIdAsync()).ReturnsAsync(userId);
            _mockTabService.Setup(s => s.GetTabByIdAsync(userId, tabId)).ReturnsAsync(expectedTab);

            // --- ACT ---
            var result = await _controller.GetTabById(tabId);

            // --- ASSERT ---
            var okResult = Assert.IsType<OkObjectResult>(result);
            var returnedTab = Assert.IsType<TabDto>(okResult.Value);
            Assert.Equal("Test Tab", returnedTab.Name);
        }

        [Fact]
        public async Task GetTabById_ShouldReturnNotFound_WhenTabDoesNotExist()
        {
            // --- ARRANGE ---
            var userId = Guid.NewGuid();
            var tabId = Guid.NewGuid();

            _mockUserService.Setup(s => s.GetUserIdAsync()).ReturnsAsync(userId);
            // Service returns null because tab wasn't found
            _mockTabService.Setup(s => s.GetTabByIdAsync(userId, tabId)).ReturnsAsync((TabDto?)null);

            // --- ACT ---
            var result = await _controller.GetTabById(tabId);

            // --- ASSERT ---
            var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
            Assert.Contains("was not found", notFoundResult.Value.ToString());
        }

        [Fact]
        public async Task CreateTab_ShouldReturnUnauthorized_WhenUserIsNotSynced()
        {
            // --- ARRANGE ---
            // Simulate the user service failing to find a profile
            var userId = Guid.NewGuid();
            _mockUserService.Setup(s => s.GetUserIdAsync()).ReturnsAsync(Guid.Empty);

            var createDto = new TabCreateDto { Name = "New Tab", InitialAmount = 100, UserId=userId };

            // --- ACT ---
            var result = await _controller.CreateTab(createDto);

            // --- ASSERT ---
            var unauthorizedResult = Assert.IsType<UnauthorizedObjectResult>(result);
            Assert.Equal("User profile not synced.", unauthorizedResult.Value);

            // Prove the service was NEVER called because we exited early
            _mockTabService.Verify(s => s.CreateTabAsync(It.IsAny<Guid>(), It.IsAny<TabCreateDto>()), Times.Never);
        }
    }
}