using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using PowerLog.Core.Contracts.IData;
using PowerLog.Core.DTOs.Common;
using PowerLog.Core.DTOs.Workout;
using PowerLog.Core.Exceptions;
using PowerLog.Core.Models;
using PowerLog.Core.Services;
using PowerLog.Core.Services.AutoMapper;
using Xunit;

namespace PowerLog.UnitTests.Services;

public class WorkoutServiceTests
{
    private readonly WorkoutService sut;
    private readonly IWorkoutRepository repository = Substitute.For<IWorkoutRepository>();
    private readonly IUnitOfWork unitOfWork = Substitute.For<IUnitOfWork>();

    public WorkoutServiceTests()
    {
        var mapperConfig = new MapperConfiguration(
            cfg => cfg.AddProfile<MappingProfile>(),
            NullLoggerFactory.Instance);
        var mapper = mapperConfig.CreateMapper();

        sut = new WorkoutService(repository, unitOfWork, mapper);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsMappedWorkoutsWithPagingInfo()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var planned1 = new DateTime(2026, 1, 1, 10, 0, 0);
        var planned2 = new DateTime(2026, 1, 2, 10, 0, 0);
        var workouts = new List<Workout>
        {
            new Workout { Planned = planned1 },
            new Workout { Planned = planned2 }
        };
        var pagination = new PaginationParamsDto { Page = 1, PageSize = 6 };

        repository.GetPagedByUserIdAsync(userId, 1, 6, Arg.Any<CancellationToken>())
            .Returns((workouts, 2));

        // Act
        var result = await sut.GetAllAsync(userId, pagination);

        // Assert
        Assert.Equal(2, result.Items.Count);
        Assert.Equal(planned1, result.Items[0].Planned);
        Assert.Equal(planned2, result.Items[1].Planned);
        Assert.Equal(1, result.Page);
        Assert.Equal(6, result.PageSize);
        Assert.Equal(2, result.TotalCount);
    }

    [Fact]
    public async Task GetAllAsync_SecondPage_PassesPagingToRepository()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var planned1 = new DateTime(2026, 1, 1, 10, 0, 0);
        var planned2 = new DateTime(2026, 1, 2, 10, 0, 0);
        var workouts = new List<Workout>
        {
            new Workout { Planned = planned1 },
            new Workout { Planned = planned2 }
        };
        var pagination = new PaginationParamsDto { Page = 2, PageSize = 3 };

        repository.GetPagedByUserIdAsync(userId, 2, 3, Arg.Any<CancellationToken>())
            .Returns((workouts, 5));

        // Act
        var result = await sut.GetAllAsync(userId, pagination);

        // Assert
        Assert.Equal(2, result.Items.Count);
        Assert.Equal(planned1, result.Items[0].Planned);
        Assert.Equal(planned2, result.Items[1].Planned);
        Assert.Equal(2, result.Page);
        Assert.Equal(3, result.PageSize);
        Assert.Equal(5, result.TotalCount);
    }

    [Fact]
    public async Task GetAllAsync_SevenItemsPageSizeSix_ReturnsTwoTotalPages()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var planned1 = new DateTime(2026, 1, 1, 10, 0, 0);
        var planned2 = new DateTime(2026, 1, 2, 10, 0, 0);
        var workouts = new List<Workout>
        {
            new Workout { Planned = planned1 },
            new Workout { Planned = planned2 }
        };
        var pagination = new PaginationParamsDto { Page = 1, PageSize = 6 };

        repository.GetPagedByUserIdAsync(userId, 1, 6, Arg.Any<CancellationToken>())
            .Returns((workouts, 7));

        // Act
        var result = await sut.GetAllAsync(userId, pagination);

        // Assert
        Assert.Equal(2, result.Items.Count);
        Assert.Equal(2, result.TotalPages);
        Assert.Equal(planned1, result.Items[0].Planned);
        Assert.Equal(planned2, result.Items[1].Planned);
        Assert.Equal(1, result.Page);
        Assert.Equal(6, result.PageSize);
        Assert.Equal(7, result.TotalCount);
    }

    [Fact]
    public async Task GetByIdAsync_WorkoutNotFound_ThrowsNotFound()
    {
        // Arrange
        var id = Guid.NewGuid();
        var userId = Guid.NewGuid();
        repository.GetByIdWithDetailsAsync(id, userId, Arg.Any<CancellationToken>()).Returns((Workout?)null);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => sut.GetByIdAsync(id, userId));
    }

    [Fact]
    public async Task GetByIdAsync_WorkoutExists_ReturnsDto()
    {
        // Arrange
        var id = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var planned = new DateTime(2026, 1, 1, 10, 0, 0);
        var workout = new Workout { WorkoutId = id, UserId = userId, Planned = planned };
        repository.GetByIdWithDetailsAsync(id, userId, Arg.Any<CancellationToken>()).Returns(workout);

        // Act
        var result = await sut.GetByIdAsync(id, userId);

        // Assert
        Assert.Equal(workout.WorkoutId, result.WorkoutId);
        Assert.Equal(workout.UserId, result.UserId);
        Assert.Equal(workout.Planned, result.Planned);
    }

    [Fact]
    public async Task CreateAsync_ActualProvided_AddsWithUtcDatesAndSaves()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var planned = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Unspecified);
        var actual = new DateTime(2026, 1, 2, 10, 0, 0, DateTimeKind.Unspecified);
        var dto = new CreateWorkoutDto { Planned = planned, Actual = actual };

        // Act
        var result = await sut.CreateAsync(dto, userId);

        // Assert
        repository.Received().Add(Arg.Is<Workout>(w =>
            w.Planned == planned &&
            w.Actual == actual &&
            w.Planned.Kind == DateTimeKind.Utc &&
            w.Actual!.Value.Kind == DateTimeKind.Utc &&
            w.UserId == userId));
        await unitOfWork.Received().SaveChangesAsync(Arg.Any<CancellationToken>());
        Assert.Equal(userId, result.UserId);
        Assert.Equal(planned, result.Planned);
        Assert.Equal(actual, result.Actual);
    }

    [Fact]
    public async Task CreateAsync_ActualIsNull_KeepsActualNull()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var planned = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Unspecified);
        var dto = new CreateWorkoutDto { Planned = planned };

        // Act
        var result = await sut.CreateAsync(dto, userId);

        // Assert
        repository.Received().Add(Arg.Is<Workout>(w =>
            w.UserId == userId &&
            w.Planned == planned &&
            w.Planned.Kind == DateTimeKind.Utc &&
            w.Actual == null));
        await unitOfWork.Received().SaveChangesAsync(Arg.Any<CancellationToken>());
        Assert.Null(result.Actual);
        Assert.Equal(planned, result.Planned);
    }

    [Fact]
    public async Task UpdateAsync_WorkoutNotFound_ThrowsNotFound()
    {
        // Arrange
        var id = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var dto = new UpdateWorkoutDto { };
        repository.GetByIdWithDetailsAsync(id, userId, Arg.Any<CancellationToken>()).Returns((Workout?)null);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => sut.UpdateAsync(dto, id, userId));
        repository.DidNotReceive().Update(Arg.Any<Workout>());
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_ActualProvided_UpdatesWithUtcDatesAndSaves()
    {
        // Arrange
        var id = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var workout = new Workout
        {
            WorkoutId = id,
            UserId = userId,
            Planned = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Unspecified),
            Actual = new DateTime(2026, 1, 2, 10, 0, 0, DateTimeKind.Unspecified)
        };

        var newPlanned = new DateTime(2026, 1, 3, 10, 0, 0, DateTimeKind.Unspecified);
        var newActual = new DateTime(2026, 1, 4, 10, 0, 0, DateTimeKind.Unspecified);
        var dto = new UpdateWorkoutDto
        {
            Planned = newPlanned,
            Actual = newActual
        };
        repository.GetByIdWithDetailsAsync(id, userId, Arg.Any<CancellationToken>()).Returns(workout);

        // Act
        var result = await sut.UpdateAsync(dto, id, userId);

        // Assert
        repository.Received().Update(workout);
        await unitOfWork.Received().SaveChangesAsync(Arg.Any<CancellationToken>());
        Assert.Equal(newActual, result.Actual);
        Assert.Equal(newPlanned, result.Planned);
        Assert.Equal(DateTimeKind.Utc, result.Actual!.Value.Kind);
        Assert.Equal(DateTimeKind.Utc, result.Planned.Kind);
        Assert.Equal(id, result.WorkoutId);
    }

    [Fact]
    public async Task UpdateAsync_ActualIsNull_ClearsActual()
    {
        // Arrange
        var id = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var workout = new Workout
        {
            WorkoutId = id,
            UserId = userId,
            Planned = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Unspecified),
            Actual = new DateTime(2026, 1, 2, 10, 0, 0, DateTimeKind.Unspecified)
        };

        var newPlanned = new DateTime(2026, 1, 3, 10, 0, 0, DateTimeKind.Unspecified);
        var dto = new UpdateWorkoutDto { Planned = newPlanned };
        repository.GetByIdWithDetailsAsync(id, userId, Arg.Any<CancellationToken>()).Returns(workout);

        // Act
        var result = await sut.UpdateAsync(dto, id, userId);

        // Assert
        repository.Received().Update(workout);
        await unitOfWork.Received().SaveChangesAsync(Arg.Any<CancellationToken>());
        Assert.Null(result.Actual);
        Assert.Equal(newPlanned, result.Planned);
        Assert.Equal(DateTimeKind.Utc, result.Planned.Kind);
        Assert.Equal(id, result.WorkoutId);
    }

    [Fact]
    public async Task DeleteAsync_WorkoutNotFound_ReturnsFalse()
    {
        // Arrange
        var id = Guid.NewGuid();
        var userId = Guid.NewGuid();
        repository.GetByIdWithDetailsAsync(id, userId, Arg.Any<CancellationToken>()).Returns((Workout?)null);

        // Act
        var result = await sut.DeleteAsync(id, userId);

        // Assert
        Assert.False(result);
        repository.DidNotReceive().Delete(Arg.Any<Workout>());
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAsync_WorkoutExists_DeletesAndReturnsTrue()
    {
        // Arrange
        var id = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var workout = new Workout { WorkoutId = id };
        repository.GetByIdWithDetailsAsync(id, userId, Arg.Any<CancellationToken>()).Returns(workout);

        // Act
        var result = await sut.DeleteAsync(id, userId);

        // Assert
        Assert.True(result);
        repository.Received().Delete(workout);
        await unitOfWork.Received().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
