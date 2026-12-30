using System.Net;
using System.Net.Http.Json;
using PowerLog.Core.DTOs.Workout;

namespace PowerLog.IntegrationTests;

public class WorkoutsTests : IClassFixture<PowerLogApiFactory>
{
    private readonly PowerLogApiFactory factory;

    public WorkoutsTests(PowerLogApiFactory factory)
    {
        this.factory = factory;
    }

    [Fact]
    public async Task Create_ThenGetById_ReturnsSameWorkout()
    {
        // Arrange
        var authorizedClient = await factory.CreateAuthorizedClientAsync();
        var dto = new CreateWorkoutDto
        {
            Planned = new DateTime(2026, 1, 10, 10,
                0, 0, DateTimeKind.Utc)
        };

        // Act
        var createResponse = await authorizedClient.PostAsJsonAsync("api/Workouts", dto);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<WorkoutDto>();
        Assert.NotNull(created);
        var getResponse = await authorizedClient.GetAsync($"api/Workouts/{created.WorkoutId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var body = await getResponse.Content.ReadFromJsonAsync<WorkoutDto>();
        Assert.NotNull(body);
        Assert.Equal(created.WorkoutId, body.WorkoutId);
        Assert.Equal(dto.Planned, body.Planned);
    }

    [Fact]
    public async Task GetById_OtherUsersWorkout_Returns404()
    {
        // Arrange
        var owner = await factory.CreateAuthorizedClientAsync();
        var stranger = await factory.CreateAuthorizedClientAsync();
        var dto = new CreateWorkoutDto
        {
            Planned = new DateTime(2026, 1, 10, 10,
                0, 0, DateTimeKind.Utc)
        };
        var createResponse = await owner.PostAsJsonAsync("api/Workouts", dto);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<WorkoutDto>();
        Assert.NotNull(created);

        // Act
        var getResponse = await stranger.GetAsync($"api/Workouts/{created.WorkoutId}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }
}
