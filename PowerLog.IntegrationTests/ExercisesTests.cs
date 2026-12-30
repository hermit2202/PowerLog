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

    [Fact]
    public async Task GetAll_PageZero_Returns400()
    {
        // Arrange
        var authorizedClient = await factory.CreateAuthorizedClientAsync();

        // Act
        var response = await authorizedClient.GetAsync("api/Exercises?page=0");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Delete_SystemExercise_Returns403()
    {
        // Arrange
        var authorizedClient = await factory.CreateAuthorizedClientAsync();

        // Act
        var response = await authorizedClient.DeleteAsync("api/Exercises/c1a7e5d2-4b3f-4e8a-9d61-0f2b7a8c1e02");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetAll_SecondPage_DoesNotRepeatFirst()
    {
        // Arrange
        var authorizedClient = await factory.CreateAuthorizedClientAsync();

        // Act
        var firstResponse = await authorizedClient.GetAsync("api/Exercises?page=1&PageSize=2");
        var secondResponse = await authorizedClient.GetAsync("api/Exercises?page=2&PageSize=2");


        // Assert
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);
        var firstBody = await firstResponse.Content.ReadFromJsonAsync<PagedResultDto<ExerciseDto>>();
        Assert.NotNull(firstBody);
        var secondBody = await secondResponse.Content.ReadFromJsonAsync<PagedResultDto<ExerciseDto>>();
        Assert.NotNull(secondBody);
        Assert.Equal(2, firstBody.Items.Count);
        Assert.Single(secondBody.Items);
        Assert.Equal(3, firstBody.TotalCount);
        Assert.DoesNotContain(firstBody.Items,
            e => e.ExerciseId == secondBody.Items[0].ExerciseId);
    }
}
