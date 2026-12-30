using AutoMapper;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using PowerLog.Core.Contracts.Common;
using PowerLog.Core.Contracts.IData;
using PowerLog.Core.DTOs.User;
using PowerLog.Core.Exceptions;
using PowerLog.Core.Models;
using PowerLog.Core.Services;
using PowerLog.Core.Services.AutoMapper;
using Xunit;

namespace PowerLog.UnitTests.Services;

public class UserServiceTests
{
    private readonly UserService sut;
    private readonly IUserRepository repository = Substitute.For<IUserRepository>();
    private readonly IUnitOfWork unitOfWork = Substitute.For<IUnitOfWork>();

    public UserServiceTests()
    {
        var mapperConfig = new MapperConfiguration(
            cfg => cfg.AddProfile<MappingProfile>(),
            NullLoggerFactory.Instance);
        var mapper = mapperConfig.CreateMapper();

        var jwtConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JwtSettings:SecretKey"] = "test-secret-key-at-least-32-characters-long",
                ["JwtSettings:Issuer"] = "PowerLogTests",
                ["JwtSettings:Audience"] = "PowerLogTestUsers"
            })
            .Build();

        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc));
        var authService = new AuthService(jwtConfig, dateTimeProvider);

        sut = new UserService(repository, unitOfWork, mapper, authService);
    }

    [Fact]
    public async Task GetById_UserNotFound_ThrowsNotFound()
    {
        // Arrange
        var id = Guid.NewGuid();
        repository.GetByIdAsync(id, Arg.Any<CancellationToken>()).Returns((User?)null);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => sut.GetById(id));
    }

    [Fact]
    public async Task GetById_UserExists_ReturnsDto()
    {
        // Arrange
        var id = Guid.NewGuid();
        var user = new User { UserId = id, UserName = "тестовый пользователь", Email = "test@mail.com" };
        repository.GetByIdAsync(id, Arg.Any<CancellationToken>()).Returns(user);

        // Act
        var result = await sut.GetById(id);

        // Assert
        Assert.Equal("тестовый пользователь", result.UserName);
        Assert.Equal("test@mail.com", result.Email);
    }

    [Fact]
    public async Task Login_UserNotFound_ThrowsUnauthorized()
    {
        // Arrange
        var dto = new LoginDto { Email = "test@mail.com", Password = "правильный пароль" };
        repository.GetByEmailAsync("test@mail.com", Arg.Any<CancellationToken>()).Returns((User?)null);

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedException>(() => sut.Login(dto));
    }

    [Fact]
    public async Task Login_WrongPassword_ThrowsUnauthorized()
    {
        // Arrange
        var dto = new LoginDto { Email = "test@mail.com", Password = "неправильный пароль" };
        var user = new User
        {
            Email = "test@mail.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("правильный пароль")
        };
        repository.GetByEmailAsync("test@mail.com", Arg.Any<CancellationToken>()).Returns(user);

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedException>(() => sut.Login(dto));
    }

    [Fact]
    public async Task Login_EmailNeedsNormalization_ReturnsResponse()
    {
        // Arrange
        var dto = new LoginDto { Email = " TEST@mail.com  ", Password = "правильный пароль" };
        var user = new User
        {
            UserId = Guid.NewGuid(),
            UserName = "тестовый пользователь",
            Email = "test@mail.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("правильный пароль")
        };
        repository.GetByEmailAsync("test@mail.com", Arg.Any<CancellationToken>()).Returns(user);

        // Act
        var result = await sut.Login(dto);

        // Assert
        Assert.Equal("test@mail.com", result.Email);
        Assert.Equal(user.UserName, result.UserName);
        Assert.Equal(user.UserId, result.UserId);
        Assert.NotEmpty(result.JwtToken);
    }

    [Fact]
    public async Task Login_ValidData_ReturnsResponse()
    {
        // Arrange
        var dto = new LoginDto { Email = "test@mail.com", Password = "правильный пароль" };
        var user = new User
        {
            UserId = Guid.NewGuid(),
            UserName = "тестовый пользователь",
            Email = "test@mail.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("правильный пароль")
        };
        repository.GetByEmailAsync("test@mail.com", Arg.Any<CancellationToken>()).Returns(user);

        // Act
        var result = await sut.Login(dto);

        // Assert
        Assert.Equal(user.Email, result.Email);
        Assert.Equal(user.UserName, result.UserName);
        Assert.Equal(user.UserId, result.UserId);
        Assert.NotEmpty(result.JwtToken);
    }

    [Fact]
    public async Task Register_EmailAlreadyExists_ThrowsConflict()
    {
        // Arrange
        var dto = new RegisterDto { Email = "test@mail.com", Password = "правильный пароль" };
        var existingUser = new User { Email = "test@mail.com" };
        repository.GetByEmailAsync("test@mail.com", Arg.Any<CancellationToken>()).Returns(existingUser);

        // Act & Assert
        await Assert.ThrowsAsync<ConflictException>(() => sut.Register(dto));
        repository.DidNotReceive().Add(Arg.Any<User>());
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Register_ExistingEmailNotNormalized_ThrowsConflict()
    {
        // Arrange
        var dto = new RegisterDto { Email = " TEST@mail.com  ", Password = "правильный пароль" };
        var existingUser = new User { Email = "test@mail.com" };
        repository.GetByEmailAsync("test@mail.com", Arg.Any<CancellationToken>()).Returns(existingUser);

        // Act & Assert
        await Assert.ThrowsAsync<ConflictException>(() => sut.Register(dto));
    }

    [Fact]
    public async Task Register_ValidData_AddsAndSaves()
    {
        // Arrange
        var dto = new RegisterDto
        {
            UserName = "тестовый пользователь",
            Email = " TEST@mail.com  ",
            Password = "правильный пароль"
        };
        repository.GetByEmailAsync("test@mail.com", Arg.Any<CancellationToken>()).Returns((User?)null);

        // Act
        var result = await sut.Register(dto);

        // Assert
        Assert.Equal("test@mail.com", result.Email);
        Assert.Equal(dto.UserName, result.UserName);
        repository.Received().Add(Arg.Is<User>(u =>
            u.Email == "test@mail.com" &&
            BCrypt.Net.BCrypt.Verify("правильный пароль", u.PasswordHash)));
        await unitOfWork.Received().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
