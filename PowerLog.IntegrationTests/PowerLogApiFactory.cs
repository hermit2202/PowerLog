using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using PowerLog.Core.DTOs.User;

namespace PowerLog.IntegrationTests;

public class PowerLogApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer postgres = new PostgreSqlBuilder("postgres:17").Build();

    public async Task InitializeAsync()
    {
        await postgres.StartAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", postgres.GetConnectionString());
        builder.UseSetting("JwtSettings:SecretKey", "integration-tests-secret-key-0123456789");
    }

    public async Task<HttpClient> CreateAuthorizedClientAsync()
    {
        var client = CreateClient();

        var email = $"{Guid.NewGuid()}@example.com";
        var password = "password123";

        var registerDto = new RegisterDto { UserName = "Тестовый пользователь", Email = email, Password = password };
        var registerResponse = await client.PostAsJsonAsync("/api/Users/register", registerDto);
        registerResponse.EnsureSuccessStatusCode();

        var loginDto = new  LoginDto { Email = email, Password = password };
        var loginResponse = await client.PostAsJsonAsync("/api/Users/login", loginDto);
        loginResponse.EnsureSuccessStatusCode();

        var body = await loginResponse.Content.ReadFromJsonAsync<LoginResponseDto>();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", body!.JwtToken);

        return client;
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await postgres.DisposeAsync();
    }
}
