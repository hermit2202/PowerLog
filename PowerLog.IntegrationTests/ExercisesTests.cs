using System.Net;

namespace PowerLog.IntegrationTests;

public class ExercisesTests : IClassFixture<PowerLogApiFactory>
{
    private readonly HttpClient client;

    public ExercisesTests(PowerLogApiFactory factory)
    {
        client = factory.CreateClient();
    }

    [Fact]
    public async Task GetAll_WithoutToken_Returns401()
    {
        // Act
        var response = await client.GetAsync("api/Exercises");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
