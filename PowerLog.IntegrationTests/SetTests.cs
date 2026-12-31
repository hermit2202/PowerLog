using System.Net;
using System.Net.Http.Json;
using PowerLog.Core.DTOs.Set;
using PowerLog.Core.DTOs.Workout;
using PowerLog.Core.DTOs.WorkoutExercise;

namespace PowerLog.IntegrationTests;

public class SetsTests : IClassFixture<PowerLogApiFactory>
{
    private readonly PowerLogApiFactory factory;
    private static readonly Guid benchPressId = Guid.Parse("c1a7e5d2-4b3f-4e8a-9d61-0f2b7a8c1e02");

    public SetsTests(PowerLogApiFactory factory)
    {
        this.factory = factory;
    }

    // создаёт тренировку с жимом и возвращает её Id и адрес подходов
    private static async Task<(Guid WorkoutId, string SetsUrl)> CreateWorkoutWithExerciseAsync(HttpClient client)
    {
        var workoutDto = new CreateWorkoutDto { Planned = new DateTime(2026, 1, 10, 10, 0, 0, DateTimeKind.Utc) };
        var workoutResponse = await client.PostAsJsonAsync("/api/Workouts", workoutDto);
        workoutResponse.EnsureSuccessStatusCode();
        var workout = await workoutResponse.Content.ReadFromJsonAsync<WorkoutDto>();

        var exerciseDto = new CreateWorkoutExerciseDto { ExerciseId = benchPressId };
        var exerciseResponse = await client.PostAsJsonAsync($"/api/workouts/{workout!.WorkoutId}/exercises", exerciseDto);
        exerciseResponse.EnsureSuccessStatusCode();
        var exercise = await exerciseResponse.Content.ReadFromJsonAsync<WorkoutExerciseDto>();

        return (workout.WorkoutId, $"/api/workouts/{workout.WorkoutId}/exercises/{exercise!.WorkoutExerciseId}/sets");
    }

    private static async Task<SetDto> AddSetAsync(HttpClient client, string setsUrl, decimal weight)
    {
        var dto = new CreateSetDto { Weight = weight, Reps = 5, Rpe = 7 };
        var response = await client.PostAsJsonAsync(setsUrl, dto);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var set = await response.Content.ReadFromJsonAsync<SetDto>();
        Assert.NotNull(set);
        return set;
    }

    [Fact]
    public async Task AddUpdateDelete_ThenGetWorkout_ReturnsActualSets()
    {
        // Arrange
        var client = await factory.CreateAuthorizedClientAsync();
        var (workoutId, setsUrl) = await CreateWorkoutWithExerciseAsync(client);
        var first = await AddSetAsync(client, setsUrl, 60);
        var second = await AddSetAsync(client, setsUrl, 60);

        // Act
        var updateResponse = await client.PutAsJsonAsync($"{setsUrl}/{second.SetId}", new UpdateSetDto { Weight = 65, Reps = 4 });
        var deleteResponse = await client.DeleteAsync($"{setsUrl}/{first.SetId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        var workout = await client.GetFromJsonAsync<WorkoutDto>($"/api/Workouts/{workoutId}");
        Assert.NotNull(workout);
        var exercise = Assert.Single(workout.Exercises);
        var set = Assert.Single(exercise.Sets);
        Assert.Equal(second.SetId, set.SetId);
        Assert.Equal(2, set.SetNumber);
        Assert.Equal(65, set.Weight);
        Assert.Equal(4, set.Reps);
        Assert.Null(set.Rpe);
    }

    [Fact]
    public async Task UpdateAndDelete_OtherUsersSet_Returns404()
    {
        // Arrange
        var owner = await factory.CreateAuthorizedClientAsync();
        var stranger = await factory.CreateAuthorizedClientAsync();
        var (workoutId, setsUrl) = await CreateWorkoutWithExerciseAsync(owner);
        var set = await AddSetAsync(owner, setsUrl, 60);

        // Act
        var updateResponse = await stranger.PutAsJsonAsync($"{setsUrl}/{set.SetId}", new UpdateSetDto { Weight = 1, Reps = 1 });
        var deleteResponse = await stranger.DeleteAsync($"{setsUrl}/{set.SetId}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, updateResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deleteResponse.StatusCode);
        var workout = await owner.GetFromJsonAsync<WorkoutDto>($"/api/Workouts/{workoutId}");
        Assert.NotNull(workout);
        Assert.Equal(60, workout.Exercises[0].Sets[0].Weight);
    }
}
