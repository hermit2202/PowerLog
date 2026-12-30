using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using NSubstitute;
using PowerLog.Core.Contracts.Common;
using PowerLog.Core.Models;
using PowerLog.Core.Services;
using Xunit;

namespace PowerLog.UnitTests.Services;

public class AuthServiceTests
{
    private static readonly DateTime now = new(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
    private readonly IDateTimeProvider dateTimeProvider = Substitute.For<IDateTimeProvider>();

    public AuthServiceTests()
    {
        dateTimeProvider.UtcNow.Returns(now);
    }

    private AuthService CreateSut(Dictionary<string, string?> settings)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();

        return new AuthService(config, dateTimeProvider);
    }

    [Fact]
    public void GenerateToken_SecretKeyMissing_ThrowsInvalidOperation()
    {
        // Arrange
        var settings = new Dictionary<string, string?>();
        var user = new User { UserId = Guid.NewGuid(), UserName = "тест", Email = "test@mail.com" };
        var sut = CreateSut(settings);

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => sut.GenerateToken(user));
    }

    [Fact]
    public void GenerateToken_ValidUser_ContainsUserClaims()
    {
        // Arrange
        var settings = new Dictionary<string, string?>
        {
            ["JwtSettings:SecretKey"] = "test-secret-key-at-least-32-characters-long",
            ["JwtSettings:Issuer"] = "PowerLogTests",
            ["JwtSettings:Audience"] = "PowerLogUsers"
        };
        var user = new User { UserId = Guid.NewGuid(), UserName = "тест", Email = "test@mail.com" };
        var sut = CreateSut(settings);

        // Act
        var token = sut.GenerateToken(user);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        // Assert
        var id = jwt.Claims.First(c => c.Type == ClaimTypes.NameIdentifier).Value;
        var name = jwt.Claims.First(c => c.Type == ClaimTypes.Name).Value;
        var email = jwt.Claims.First(c => c.Type == ClaimTypes.Email).Value;

        Assert.Equal(user.UserId.ToString(), id);
        Assert.Equal(user.UserName, name);
        Assert.Equal(user.Email, email);
    }

    [Fact]
    public void GenerateToken_ValidUser_ContainsConfiguredIssuerAndAudience()
    {
        // Arrange
        var settings = new Dictionary<string, string?>
        {
            ["JwtSettings:SecretKey"] = "test-secret-key-at-least-32-characters-long",
            ["JwtSettings:Issuer"] = "PowerLogTests",
            ["JwtSettings:Audience"] = "PowerLogUsers"
        };
        var user = new User { UserId = Guid.NewGuid(), UserName = "тест", Email = "test@mail.com" };
        var sut = CreateSut(settings);

        // Act
        var token = sut.GenerateToken(user);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        // Assert
        Assert.Equal("PowerLogTests", jwt.Issuer);
        Assert.Contains("PowerLogUsers", jwt.Audiences);
    }

    [Fact]
    public void GenerateToken_ExpirationNotConfigured_ExpiresInSixtyMinutes()
    {
        // Arrange
        var settings = new Dictionary<string, string?>
        {
            ["JwtSettings:SecretKey"] = "test-secret-key-at-least-32-characters-long",
            ["JwtSettings:Issuer"] = "PowerLogTests",
            ["JwtSettings:Audience"] = "PowerLogUsers"
        };
        var user = new User { UserId = Guid.NewGuid(), UserName = "тест", Email = "test@mail.com" };
        var sut = CreateSut(settings);

        // Act
        var token = sut.GenerateToken(user);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        // Assert
        Assert.Equal(now.AddMinutes(60), jwt.ValidTo);
    }

    [Fact]
    public void GenerateToken_ExpirationConfigured_UsesConfiguredMinutes()
    {
        // Arrange
        var settings = new Dictionary<string, string?>
        {
            ["JwtSettings:SecretKey"] = "test-secret-key-at-least-32-characters-long",
            ["JwtSettings:Issuer"] = "PowerLogTests",
            ["JwtSettings:Audience"] = "PowerLogUsers",
            ["JwtSettings:ExpirationInMinutes"] = "15"
        };
        var user = new User { UserId = Guid.NewGuid(), UserName = "тест", Email = "test@mail.com" };
        var sut = CreateSut(settings);

        // Act
        var token = sut.GenerateToken(user);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        // Assert
        Assert.Equal(now.AddMinutes(15), jwt.ValidTo);
    }

    [Fact]
    public void GenerateToken_ValidUser_IsSignedWithSecretKey()
    {
        // Arrange
        var secret = "test-secret-key-at-least-32-characters-long";
        var wrongSecret = "another-secret-key-at-least-32-characters";
        var settings = new Dictionary<string, string?>
        {
            ["JwtSettings:SecretKey"] = secret,
            ["JwtSettings:Issuer"] = "PowerLogTests",
            ["JwtSettings:Audience"] = "PowerLogUsers"
        };
        var user = new User { UserId = Guid.NewGuid(), UserName = "тест", Email = "test@mail.com" };
        var sut = CreateSut(settings);

        // Act
        var token = sut.GenerateToken(user);

        // Assert
        var handler = new JwtSecurityTokenHandler();
        var parameters = new TokenValidationParameters
        {
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
            ValidateIssuerSigningKey = true,
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = false
        };
        var wrongParameters = new TokenValidationParameters
        {
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(wrongSecret)),
            ValidateIssuerSigningKey = true,
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = false
        };

        var exception = Record.Exception(() => handler.ValidateToken(token, parameters, out _));
        Assert.Null(exception);

        Assert.ThrowsAny<SecurityTokenException>(() => handler.ValidateToken(token, wrongParameters, out _));
    }
}
