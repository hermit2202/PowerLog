using System.Net;
using System.Net.Http.Json;
using PowerLog.Core.DTOs.Set;
using PowerLog.Core.DTOs.Workout;
using PowerLog.Core.DTOs.WorkoutExercise;

namespace PowerLog.IntegrationTests;

public class WorkoutExercisesTests : IClassFixture<PowerLogApiFactory>
{
    private readonly PowerLogApiFactory factory;
    private static readonly Guid benchPressId = Guid.Parse("c1a7e5d2-4b3f-4e8a-9d61-0f2b7a8c1e02");
    private static readonly Guid deadliftId = Guid.Parse("c1a7e5d2-4b3f-4e8a-9d61-0f2b7a8c1e03");

    public WorkoutExercisesTests(PowerLogApiFactory factory)
    {
        this.factory = factory;
    }

    private static async Task<Guid> CreateWorkoutAsync(HttpClient client)
    {
        var dto = new CreateWorkoutDto { Planned = new DateTime(2026, 1, 10, 10, 0, 0, DateTimeKind.Utc) };
        var response = await client.PostAsJsonAsync("/api/Workouts", dto);
        response.EnsureSuccessStatusCode();
        var workout = await response.Content.ReadFromJsonAsync<WorkoutDto>();
        return workout!.WorkoutId;
    }

    private static Task<HttpResponseMessage> AddExerciseAsync(HttpClient client, Guid workoutId, Guid exerciseId)
    {
        var dto = new CreateWorkoutExerciseDto
        {
            ExerciseId = exerciseId,
            Sets = new List<CreateSetDto>
            {
                new CreateSetDto { Weight = 60, Reps = 5, Rpe = 7 },
                new CreateSetDto { Weight = 65, Reps = 5 }
            }
        };
        return client.PostAsJsonAsync($"/api/workouts/{workoutId}/exercises", dto);
    }

    [Fact]
    public async Task Add_ThenGetWorkout_ReturnsExercisesAndSetsInOrder()
    {
        // Arrange
        var client = await factory.CreateAuthorizedClientAsync();
        var workoutId = await CreateWorkoutAsync(client);

        // Act
        var firstResponse = await AddExerciseAsync(client, workoutId, deadliftId);
        var secondResponse = await AddExerciseAsync(client, workoutId, benchPressId);

        // Assert
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Created, secondResponse.StatusCode);
        var workout = await client.GetFromJsonAsync<WorkoutDto>($"/api/Workouts/{workoutId}");
        Assert.NotNull(workout);
        Assert.Equal(new[] { deadliftId, benchPressId }, workout.Exercises.Select(e => e.ExerciseId));
        Assert.Equal(new[] { 60m, 65m }, workout.Exercises[0].Sets.Select(s => s.Weight));
        Assert.Null(workout.Exercises[0].Sets[1].Rpe);
    }

    [Fact]
    public async Task Add_OtherUsersWorkout_Returns404()
    {
        // Arrange
        var owner = await factory.CreateAuthorizedClientAsync();
        var stranger = await factory.CreateAuthorizedClientAsync();
        var workoutId = await CreateWorkoutAsync(owner);

        // Act
        var response = await AddExerciseAsync(stranger, workoutId, benchPressId);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_ExerciseWithSets_RemovesItFromWorkout()
    {
        // Arrange
        var client = await factory.CreateAuthorizedClientAsync();
        var workoutId = await CreateWorkoutAsync(client);
        var addResponse = await AddExerciseAsync(client, workoutId, benchPressId);
        Assert.Equal(HttpStatusCode.Created, addResponse.StatusCode);
        var added = await addResponse.Content.ReadFromJsonAsync<WorkoutExerciseDto>();
        Assert.NotNull(added);
        var url = $"/api/workouts/{workoutId}/exercises/{added.WorkoutExerciseId}";

        // Act
        var firstDelete = await client.DeleteAsync(url);
        var secondDelete = await client.DeleteAsync(url);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, firstDelete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, secondDelete.StatusCode);
        var workout = await client.GetFromJsonAsync<WorkoutDto>($"/api/Workouts/{workoutId}");
        Assert.NotNull(workout);
        Assert.Empty(workout.Exercises);
    }
}
