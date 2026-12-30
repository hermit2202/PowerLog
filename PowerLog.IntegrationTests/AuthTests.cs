using System.Net;
using System.Net.Http.Json;
using PowerLog.Core.DTOs.User;

namespace PowerLog.IntegrationTests;

public class AuthTests : IClassFixture<PowerLogApiFactory>
{
    private readonly HttpClient client;

    public AuthTests(PowerLogApiFactory factory)
    {
        client = factory.CreateClient();
    }

    [Fact]
    public async Task Login_AfterRegister_ReturnsToken()
    {
        // Arrange
        var email = $"{Guid.NewGuid()}@example.com";
        var password = "password123";

        // регистрация
        var registerDto = new RegisterDto { UserName = "Тестовый пользователь", Email = email, Password = password };
        var registerResponse = await client.PostAsJsonAsync("/api/Users/register", registerDto);
        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

        // Act: вход
        var loginDto = new  LoginDto { Email = email, Password = password };
        var loginResponse = await client.PostAsJsonAsync("/api/Users/login", loginDto);

        // Assert
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var body = await loginResponse.Content.ReadFromJsonAsync<LoginResponseDto>();
        Assert.NotNull(body);
        Assert.False(string.IsNullOrEmpty(body.JwtToken));
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401()
    {
        // Arrange
        var email = $"{Guid.NewGuid()}@example.com";
        var password = "password123";
        var registerDto = new RegisterDto { UserName = "Тестовый пользователь", Email = email, Password = password };
        var registerResponse = await client.PostAsJsonAsync("/api/Users/register", registerDto);
        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

        // Act
        var loginDto = new  LoginDto { Email = email, Password = "wrongpassword" };
        var loginResponse = await client.PostAsJsonAsync("/api/Users/login", loginDto);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, loginResponse.StatusCode);
    }

    [Fact]
    public async Task Register_DuplicateEmail_Returns409()
    {
        // Arrange
        var email = $"{Guid.NewGuid()}@example.com";
        var registerDto = new RegisterDto { UserName = "Тестовый пользователь", Email =  email, Password = "password123" };
        var firstResponse = await client.PostAsJsonAsync("/api/Users/register", registerDto);
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);

        // Act
        var secondResponse = await client.PostAsJsonAsync("/api/Users/register", registerDto);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
    }
}
