using Microsoft.AspNetCore.Mvc;
using Moq;
using PennyMonster.Controllers;
using PennyMonster.DTOs;
using PennyMonster.Services;
using Xunit;

namespace PennyMonsterTest.Controllers
{
    public class AuthControllerTests
    {
        private readonly Mock<IAuthService> _mockAuthService;
        private readonly AuthController _controller;

        public AuthControllerTests()
        {
            _mockAuthService = new Mock<IAuthService>();
            _controller = new AuthController(_mockAuthService.Object);
        }

        [Fact]
        public void GetToken_ShouldReturnOk_WithGeneratedToken()
        {
            var request = new TokenRequestDto
            {
                FirebaseUid = "dev-test-uid",
                Email = "developer@pennymonster.io",
                FirstName = "Dev",
                LastName = "User"
            };

            var fakeJwtString = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.FakePayload.FakeSignature";

            _mockAuthService.Setup(s => s.GenerateMockToken(request))
                .Returns(fakeJwtString);

            var result = _controller.GetToken(request);


            var okResult = Assert.IsType<OkObjectResult>(result);

            var responseDto = Assert.IsType<TokenResponseDto>(okResult.Value);

            Assert.Equal(fakeJwtString, responseDto.Token);

            _mockAuthService.Verify(s => s.GenerateMockToken(request), Times.Once);
        }
    }
}