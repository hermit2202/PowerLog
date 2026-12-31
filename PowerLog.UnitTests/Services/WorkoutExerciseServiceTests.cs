using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using PowerLog.Core.Contracts.IData;
using PowerLog.Core.DTOs.Set;
using PowerLog.Core.DTOs.WorkoutExercise;
using PowerLog.Core.Exceptions;
using PowerLog.Core.Models;
using PowerLog.Core.Services;
using PowerLog.Core.Services.AutoMapper;
using Xunit;

namespace PowerLog.UnitTests.Services;

public class WorkoutExerciseServiceTests
{
    private readonly WorkoutExerciseService sut;
    private readonly IWorkoutExerciseRepository workoutExerciseRepository = Substitute.For<IWorkoutExerciseRepository>();
    private readonly IUnitOfWork unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IWorkoutRepository workoutRepository = Substitute.For<IWorkoutRepository>();
    private readonly IExerciseRepository exerciseRepository = Substitute.For<IExerciseRepository>();

    public WorkoutExerciseServiceTests()
    {
        var mapperConfig = new MapperConfiguration(
            cfg => cfg.AddProfile<MappingProfile>(),
            NullLoggerFactory.Instance);
        var mapper = mapperConfig.CreateMapper();

        sut = new WorkoutExerciseService(workoutRepository, exerciseRepository,
            workoutExerciseRepository, unitOfWork, mapper);
    }

    [Fact]
    public async Task AddAsync_WorkoutNotFound_ThrowsNotFound()
    {
        // Arrange
        var workoutId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var dto = new CreateWorkoutExerciseDto { ExerciseId = Guid.NewGuid() };
        workoutRepository.GetByIdWithDetailsAsync(workoutId, userId, Arg.Any<CancellationToken>())
            .Returns((Workout?)null);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => sut.AddAsync(workoutId, dto, userId));
        workoutExerciseRepository.DidNotReceive().Add(Arg.Any<WorkoutExercise>());
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AddAsync_ExerciseNotAvailable_ThrowsNotFound()
    {
        // Arrange
        var workoutId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var dto = new CreateWorkoutExerciseDto { ExerciseId = Guid.NewGuid() };
        workoutRepository.GetByIdWithDetailsAsync(workoutId, userId, Arg.Any<CancellationToken>())
            .Returns(new Workout { WorkoutId = workoutId });
        exerciseRepository.GetAvailableByIdAsync(dto.ExerciseId, userId, Arg.Any<CancellationToken>())
            .Returns((Exercise?)null);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => sut.AddAsync(workoutId, dto, userId));
        workoutExerciseRepository.DidNotReceive().Add(Arg.Any<WorkoutExercise>());
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AddAsync_EmptyWorkout_SetsOrderToOne()
    {
        // Arrange
        var workoutId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var dto = new CreateWorkoutExerciseDto
        {
            ExerciseId = Guid.NewGuid(),
            Sets = new List<CreateSetDto>
            {
                new CreateSetDto { Weight = 60, Reps = 5, Rpe = 7 },
                new CreateSetDto { Weight = 65, Reps = 5, Rpe = 8 }
            }
        };
        workoutRepository.GetByIdWithDetailsAsync(workoutId, userId, Arg.Any<CancellationToken>())
            .Returns(new Workout { WorkoutId = workoutId });
        exerciseRepository.GetAvailableByIdAsync(dto.ExerciseId, userId, Arg.Any<CancellationToken>())
            .Returns(new Exercise { ExerciseId = dto.ExerciseId });

        // Act
        var result = await sut.AddAsync(workoutId, dto, userId);

        // Assert
        // Assert
        Assert.Equal(1, result.Order);
        Assert.Equal(2, result.Sets.Count);
        Assert.Equal(1, result.Sets[0].SetNumber);
        Assert.Equal(60, result.Sets[0].Weight);
        Assert.Equal(2, result.Sets[1].SetNumber);
        Assert.Equal(65, result.Sets[1].Weight);
        workoutExerciseRepository.Received().Add(Arg.Is<WorkoutExercise>(we =>
            we.WorkoutId == workoutId && we.ExerciseId == dto.ExerciseId));
        await unitOfWork.Received().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

        [Fact]
    public async Task AddAsync_WorkoutHasGapInOrder_UsesMaxPlusOne()
    {
        // Arrange
        var workoutId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var dto = new CreateWorkoutExerciseDto { ExerciseId = Guid.NewGuid() };
        var workout = new Workout
        {
            WorkoutId = workoutId,
            WorkoutExercises = new List<WorkoutExercise>
            {
                new WorkoutExercise { Order = 1 },
                new WorkoutExercise { Order = 3 }
            }
        };
        workoutRepository.GetByIdWithDetailsAsync(workoutId, userId, Arg.Any<CancellationToken>())
            .Returns(workout);
        exerciseRepository.GetAvailableByIdAsync(dto.ExerciseId, userId, Arg.Any<CancellationToken>())
            .Returns(new Exercise { ExerciseId = dto.ExerciseId });

        // Act
        var result = await sut.AddAsync(workoutId, dto, userId);

        // Assert
        Assert.Equal(4, result.Order);
    }

    [Fact]
    public async Task DeleteAsync_ExerciseNotInWorkout_ThrowsNotFound()
    {
        // Arrange
        var workoutId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var workout = new Workout
        {
            WorkoutId = workoutId,
            WorkoutExercises = new List<WorkoutExercise>
            {
                new WorkoutExercise { WorkoutExerciseId = Guid.NewGuid() }
            }
        };
        workoutRepository.GetByIdWithDetailsAsync(workoutId, userId, Arg.Any<CancellationToken>())
            .Returns(workout);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => sut.DeleteAsync(workoutId, Guid.NewGuid(), userId));
        workoutExerciseRepository.DidNotReceive().Delete(Arg.Any<WorkoutExercise>());
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAsync_ExerciseInWorkout_DeletesAndSaves()
    {
        // Arrange
        var workoutId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var target = new WorkoutExercise { WorkoutExerciseId = Guid.NewGuid() };
        var other = new WorkoutExercise { WorkoutExerciseId = Guid.NewGuid() };
        var workout = new Workout
        {
            WorkoutId = workoutId,
            WorkoutExercises = new List<WorkoutExercise> { other, target }
        };
        workoutRepository.GetByIdWithDetailsAsync(workoutId, userId, Arg.Any<CancellationToken>())
            .Returns(workout);

        // Act
        await sut.DeleteAsync(workoutId, target.WorkoutExerciseId, userId);

        // Assert
        workoutExerciseRepository.Received(1).Delete(target);
        workoutExerciseRepository.DidNotReceive().Delete(other);
        await unitOfWork.Received().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
