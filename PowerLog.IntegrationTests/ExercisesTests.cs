using System.Net;
using System.Net.Http.Json;
using PowerLog.Core.DTOs.Common;
using PowerLog.Core.DTOs.Exercise;

namespace PowerLog.IntegrationTests;

public class ExercisesTests : IClassFixture<PowerLogApiFactory>
{
    private readonly PowerLogApiFactory factory;
    private readonly HttpClient client;

    public ExercisesTests(PowerLogApiFactory factory)
    {
        this.factory = factory;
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

    [Fact]
    public async Task GetAll_WithToken_ReturnsExercisesSortedByName()
    {
        // Arrange
        var authorizedClient = await factory.CreateAuthorizedClientAsync();

        // Act
        var response = await authorizedClient.GetAsync("api/Exercises");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<PagedResultDto<ExerciseDto>>();
        Assert.NotNull(body);
        Assert.Equal("Жим лёжа", body.Items[0].Name);
        Assert.Equal("Приседания со штангой", body.Items[1].Name);
        Assert.Equal("Становая тяга", body.Items[2].Name);
    }
}
