using System.Net.Http.Json;
using PowerLog.Core.DTOs.PersonalRecord;
using PowerLog.Core.DTOs.Common;
using System.Net;

namespace PowerLog.IntegrationTests;

public class PersonalRecordsTests : IClassFixture<PowerLogApiFactory>
{
    private readonly PowerLogApiFactory factory;
    private static readonly Guid benchPressId = Guid.Parse("c1a7e5d2-4b3f-4e8a-9d61-0f2b7a8c1e02");
    private static readonly Guid deadliftId = Guid.Parse("c1a7e5d2-4b3f-4e8a-9d61-0f2b7a8c1e03");

    private static async Task CreateRecordAsync(HttpClient client, Guid exerciseId, decimal weight)
    {
        var dto = new CreatePersonalRecordDto { ExerciseId = exerciseId, Weight = weight, Reps = 5, Rpe = 8 };
        var response = await client.PostAsJsonAsync("api/PersonalRecords", dto);
        response.EnsureSuccessStatusCode();
    }

    public PersonalRecordsTests(PowerLogApiFactory factory)
    {
        this.factory = factory;
    }

    [Fact]
    public async Task GetAll_WithExerciseId_ReturnsOnlyThatExercise()
    {
        // Arrange
        var authorizedClient = await factory.CreateAuthorizedClientAsync();
        await CreateRecordAsync(authorizedClient, benchPressId, 60);
        await CreateRecordAsync(authorizedClient, benchPressId, 65);
        await CreateRecordAsync(authorizedClient, deadliftId, 100);

        // Act
        var response = await authorizedClient.GetAsync($"/api/PersonalRecords?exerciseId={benchPressId}&pageSize=1");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<PagedResultDto<PersonalRecordDto>>();
        Assert.NotNull(body);
        var record = Assert.Single(body.Items);
        Assert.Equal(65, record.Weight);
        Assert.Equal(2, body.TotalCount);
        Assert.Equal(2, body.TotalPages);
    }

    [Fact]
    public async Task GetAll_WithoutExerciseId_ReturnsAllExercises()
    {
        // Arrange
        var authorizedClient = await factory.CreateAuthorizedClientAsync();
        await CreateRecordAsync(authorizedClient, benchPressId, 60);
        await CreateRecordAsync(authorizedClient, deadliftId, 100);

        // Act
        var response = await authorizedClient.GetAsync($"/api/PersonalRecords");

        // Assert
        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<PagedResultDto<PersonalRecordDto>>();
        Assert.NotNull(body);
        Assert.Equal(2, body.TotalCount);
        Assert.Contains(body.Items, r => r.ExerciseId == benchPressId);
        Assert.Contains(body.Items, r => r.ExerciseId == deadliftId);
    }
}
