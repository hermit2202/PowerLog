using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using PowerLog.Core.Contracts.IData;
using PowerLog.Core.Services;
using PowerLog.Core.Services.AutoMapper;
using PowerLog.Core.DTOs.Set;
using PowerLog.Core.Exceptions;
using PowerLog.Core.Models;
using Xunit;

namespace PowerLog.UnitTests.Services;

public class SetServiceTests
{
    private readonly SetService sut;
    private readonly IWorkoutRepository workoutRepository = Substitute.For<IWorkoutRepository>();
    private readonly ISetRepository setRepository = Substitute.For<ISetRepository>();
    private readonly IUnitOfWork unitOfWork = Substitute.For<IUnitOfWork>();

    public SetServiceTests()
    {
        var mapperConfig = new MapperConfiguration(
            cfg => cfg.AddProfile<MappingProfile>(),
            NullLoggerFactory.Instance);
        var mapper = mapperConfig.CreateMapper();

        sut = new SetService(workoutRepository, setRepository, unitOfWork, mapper);
    }

    [Fact]
    public async Task AddAsync_ExerciseNotInWorkout_ThrowsNotFound()
    {
        // Arrange
        var workoutId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var dto = new CreateSetDto { Weight = 60, Reps = 5 };
        workoutRepository.GetByIdWithDetailsAsync(workoutId, userId, Arg.Any<CancellationToken>())
            .Returns(new Workout { WorkoutId = workoutId });

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => sut.AddAsync(workoutId, Guid.NewGuid(), dto, userId));
        setRepository.DidNotReceive().Add(Arg.Any<Set>());
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AddAsync_ExerciseHasSets_UsesMaxPlusOne()
    {
        // Arrange
        var workoutId = Guid.NewGuid();
        var workoutExerciseId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var dto = new CreateSetDto { Weight = 60, Reps = 5, Rpe = 7 };
        var workout = new Workout
        {
            WorkoutId = workoutId,
            WorkoutExercises = new List<WorkoutExercise>
            {
                new WorkoutExercise
                {
                    WorkoutExerciseId = workoutExerciseId,
                    Sets = new List<Set> { new Set { SetNumber = 1 }, new Set { SetNumber = 3 } }
                }
            }
        };
        workoutRepository.GetByIdWithDetailsAsync(workoutId, userId, Arg.Any<CancellationToken>())
            .Returns(workout);

        // Act
        var result = await sut.AddAsync(workoutId, workoutExerciseId, dto, userId);

        // Assert
        Assert.Equal(4, result.SetNumber);
        Assert.Equal(60, result.Weight);
        Assert.Equal(5, result.Reps);
        Assert.Equal(7, result.Rpe);
        setRepository.Received().Add(Arg.Is<Set>(s => s.WorkoutExerciseId == workoutExerciseId));
        await unitOfWork.Received().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_SetNotFound_ThrowsNotFound()
    {
        // Arrange
        var workoutId = Guid.NewGuid();
        var workoutExerciseId = Guid.NewGuid();
        var id = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var dto = new UpdateSetDto { Weight = 65, Reps = 4 };
        setRepository.GetByIdAsync(id, workoutExerciseId, workoutId, userId, Arg.Any<CancellationToken>())
            .Returns((Set?)null);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => sut.UpdateAsync(workoutId, workoutExerciseId, id, dto, userId));
        setRepository.DidNotReceive().Update(Arg.Any<Set>());
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_ValidData_UpdatesFieldsAndKeepsSetNumber()
    {
        // Arrange
        var workoutId = Guid.NewGuid();
        var workoutExerciseId = Guid.NewGuid();
        var id = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var set = new Set { SetId = id, SetNumber = 2, Weight = 60, Reps = 5, Rpe = 7 };
        var dto = new UpdateSetDto { Weight = 65, Reps = 4 };
        setRepository.GetByIdAsync(id, workoutExerciseId, workoutId, userId, Arg.Any<CancellationToken>())
            .Returns(set);

        // Act
        var result = await sut.UpdateAsync(workoutId, workoutExerciseId, id, dto, userId);

        // Assert
        Assert.Equal(id, result.SetId);
        Assert.Equal(2, result.SetNumber);
        Assert.Equal(65, result.Weight);
        Assert.Equal(4, result.Reps);
        Assert.Null(result.Rpe);
        setRepository.Received().Update(set);
        await unitOfWork.Received().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAsync_SetExists_DeletesAndSaves()
    {
        // Arrange
        var workoutId = Guid.NewGuid();
        var workoutExerciseId = Guid.NewGuid();
        var id = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var set = new Set { SetId = id };
        setRepository.GetByIdAsync(id, workoutExerciseId, workoutId, userId, Arg.Any<CancellationToken>())
            .Returns(set);

        // Act
        await sut.DeleteAsync(workoutId, workoutExerciseId, id, userId);

        // Assert
        setRepository.Received().Delete(set);
        await unitOfWork.Received().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
