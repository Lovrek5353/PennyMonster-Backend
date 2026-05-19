using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using PennyMonster.DTOs;
using PennyMonster.Services;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Xunit;

namespace PennyMonsterTest
{
    public class AuthServiceTests
    {
        [Fact]
        public void GenerateMockToken_ShouldReturnValidJwt_WithCorrectClaims()
        {
            var mockConfig = new Mock<IConfiguration>();
            mockConfig.Setup(c => c["Jwt:Key"]).Returns("ThisIsASecretKeyForTestingOnly12345!");
            mockConfig.Setup(c => c["Jwt:Issuer"]).Returns("PennyMonsterTest");
            mockConfig.Setup(c => c["Jwt:Audience"]).Returns("PennyMonsterUsers");

            var mockLogger = new Mock<ILogger<AuthService>>();
            var service = new AuthService(mockConfig.Object, mockLogger.Object);

            var request = new TokenRequestDto
            {
                FirebaseUid = "test-uid-999",
                Email = "dev@pennymonster.io",
                FirstName = "Test",
                LastName = "User"
            };

            var tokenString = service.GenerateMockToken(request);

            Assert.False(string.IsNullOrWhiteSpace(tokenString));

            var handler = new JwtSecurityTokenHandler();
            var jwtToken = handler.ReadJwtToken(tokenString);

            Assert.Equal("test-uid-999", jwtToken.Claims.First(c => c.Type == ClaimTypes.NameIdentifier).Value);
            Assert.Equal("dev@pennymonster.io", jwtToken.Claims.First(c => c.Type == ClaimTypes.Email).Value);
            Assert.Equal("Test", jwtToken.Claims.First(c => c.Type == "given_name").Value);
            Assert.Equal("User", jwtToken.Claims.First(c => c.Type == "family_name").Value);

            Assert.Equal("PennyMonsterTest", jwtToken.Issuer);
            Assert.Contains("PennyMonsterUsers", jwtToken.Audiences);

            Assert.True(jwtToken.ValidTo > DateTime.UtcNow);
        }

        [Fact]
        public void GenerateMockToken_ShouldLogWarning_WhenCalled()
        {
            var mockConfig = new Mock<IConfiguration>();

            mockConfig.Setup(c => c["Jwt:Key"]).Returns("ThisIsASecretKeyForTestingOnly_32_Chars!");

            var mockLogger = new Mock<ILogger<AuthService>>();
            var service = new AuthService(mockConfig.Object, mockLogger.Object);

            var request = new TokenRequestDto { FirebaseUid = "abc" };

            service.GenerateMockToken(request);

            mockLogger.Verify(
                x => x.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("GenerateMockToken was called")),
                    It.IsAny<Exception>(),
                    It.Is<Func<It.IsAnyType, Exception?, string>>((v, t) => true)),
                Times.Once);
        }
    }
}