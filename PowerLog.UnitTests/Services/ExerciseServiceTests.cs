using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using PowerLog.Core.Contracts.Common;
using PowerLog.Core.Contracts.IData;
using PowerLog.Core.DTOs.Common;
using PowerLog.Core.DTOs.Exercise;
using PowerLog.Core.Exceptions;
using PowerLog.Core.Models;
using PowerLog.Core.Services;
using PowerLog.Core.Services.AutoMapper;
using Xunit;

namespace PowerLog.UnitTests.Services;

public class ExerciseServiceTests
{
    private readonly ExerciseService sut;
    private readonly IExerciseRepository repository = Substitute.For<IExerciseRepository>();
    private readonly IUnitOfWork unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IDateTimeProvider dateTimeProvider = Substitute.For<IDateTimeProvider>();

    public ExerciseServiceTests()
    {
        var config = new MapperConfiguration(
            cfg => cfg.AddProfile<MappingProfile>(),
            NullLoggerFactory.Instance);

        var mapper = config.CreateMapper();

        sut = new ExerciseService(repository, unitOfWork,
            mapper, dateTimeProvider);
    }

    [Fact]
    public async Task DeleteAsync_SystemExercise_ThrowsForbidden()
    {
        // Arrange
        var exerciseId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var exercise = new Exercise{ ExerciseId = exerciseId, Name = "Тестовое упражнение"};
        repository.GetAvailableByIdAsync(exerciseId, userId, Arg.Any<CancellationToken>()).Returns(exercise);

        // Act & Assert
        await Assert.ThrowsAsync<ForbiddenException>(() => sut.DeleteAsync(exerciseId, userId));

        repository.DidNotReceive().Delete(Arg.Any<Exercise>());
        repository.DidNotReceive().Update(Arg.Any<Exercise>());
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAsync_ExerciseNotFound_ThrowsNotFound()
    {
        // Arrange
        var exerciseId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        repository.GetAvailableByIdAsync(exerciseId, userId, Arg.Any<CancellationToken>()).Returns((Exercise?)null);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => sut.DeleteAsync(exerciseId, userId));

        repository.DidNotReceive().Delete(Arg.Any<Exercise>());
        repository.DidNotReceive().Update(Arg.Any<Exercise>());
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAsync_UnusedExercise_DeletesPhysically()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var exerciseId = Guid.NewGuid();
        var exercise = new Exercise{ ExerciseId =  exerciseId, UserId =  userId, Name = "Тестовое упражнение"};
        repository.GetAvailableByIdAsync(exerciseId, userId, Arg.Any<CancellationToken>()).Returns(exercise);
        repository.IsUsedAsync(exerciseId, Arg.Any<CancellationToken>()).Returns(false);

        // Act
        await sut.DeleteAsync(exerciseId, userId);

        // Assert
        repository.Received().Delete(exercise);
        repository.DidNotReceive().Update(Arg.Any<Exercise>());
        await unitOfWork.Received().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAsync_UsedExercise_SoftDeletes()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var exerciseId = Guid.NewGuid();
        var date = new DateTime(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);
        var exercise = new Exercise{ ExerciseId =  exerciseId, UserId =  userId, Name = "Тестовое упражнение"};
        repository.GetAvailableByIdAsync(exerciseId, userId, Arg.Any<CancellationToken>()).Returns(exercise);
        repository.IsUsedAsync(exerciseId, Arg.Any<CancellationToken>()).Returns(true);
        dateTimeProvider.UtcNow.Returns(date);

        // Act
        await sut.DeleteAsync(exerciseId, userId);

        // Assert
        repository.Received().Update(exercise);
        repository.DidNotReceive().Delete(Arg.Any<Exercise>());
        Assert.Equal(date, exercise.DeletedAt);
        Assert.True(exercise.IsDeleted);
        await unitOfWork.Received().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_ExerciseNotFound_ThrowsNotFound()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var exerciseId = Guid.NewGuid();
        var dto = new UpdateExerciseDto { Name = "Тестовое упражнение" };
        repository.GetAvailableByIdAsync(exerciseId, userId, Arg.Any<CancellationToken>()).Returns((Exercise?) null);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => sut.UpdateAsync(exerciseId, dto, userId));
        repository.DidNotReceive().Update(Arg.Any<Exercise>());
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        await repository.DidNotReceive().NameExistsAsync(Arg.Any<string>(), Arg.Any<Guid>(),
            Arg.Any<Guid?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_SystemExercise_ThrowsForbidden()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var exerciseId = Guid.NewGuid();
        var exercise = new Exercise { ExerciseId = exerciseId, Name = "Тестовое упражнение" };
        var dto = new UpdateExerciseDto { Name = "Тестовое упражнение" };
        repository.GetAvailableByIdAsync(exerciseId, userId, Arg.Any<CancellationToken>()).Returns(exercise);

        // Act & Assert
        await Assert.ThrowsAsync<ForbiddenException>(() => sut.UpdateAsync(exerciseId, dto, userId));
        repository.DidNotReceive().Update(Arg.Any<Exercise>());
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        await repository.DidNotReceive().NameExistsAsync(Arg.Any<string>(), Arg.Any<Guid>(),
            Arg.Any<Guid?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_NameAlreadyExists_ThrowsConflict()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var exerciseId = Guid.NewGuid();
        var exercise = new Exercise { Name = "Тестовое упражнение", UserId = userId, ExerciseId = exerciseId};
        var dto = new UpdateExerciseDto { Name = "Новое имя упражнения" };
        repository.GetAvailableByIdAsync(exerciseId, userId, Arg.Any<CancellationToken>()).Returns(exercise);
        repository.NameExistsAsync(dto.Name, userId, exerciseId, Arg.Any<CancellationToken>()).Returns(true);

        // Act & Assert
        await Assert.ThrowsAsync<ConflictException>(() => sut.UpdateAsync(exerciseId, dto, userId));
        repository.DidNotReceive().Update(Arg.Any<Exercise>());
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        await repository.Received().NameExistsAsync(dto.Name, userId, exerciseId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_ValidData_UpdatesAndSaves()
    {
        // Arrange
        var exerciseId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var exercise = new Exercise { Name = "Тестовое упражнение", UserId = userId, ExerciseId = exerciseId };
        var dto = new UpdateExerciseDto { Name = "  Новое имя упражнения  ",  Description = "Тестовое" };
        repository.GetAvailableByIdAsync(exerciseId, userId, Arg.Any<CancellationToken>()).Returns(exercise);
        repository.NameExistsAsync(dto.Name, userId, exerciseId, Arg.Any<CancellationToken>()).Returns(false);

        // Act
        var result = await sut.UpdateAsync(exerciseId, dto, userId);

        // Assert
        repository.Received().Update(exercise);
        await unitOfWork.Received().SaveChangesAsync(Arg.Any<CancellationToken>());
        Assert.Equal("Новое имя упражнения", exercise.Name);
        Assert.Equal("Новое имя упражнения", result.Name);
        Assert.Equal("Тестовое", exercise.Description);
    }

    [Fact]
    public async Task CreateAsync_NameAlreadyExists_ThrowsConflict()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var dto = new CreateExerciseDto { Name = "Тестовое упражнение" };
        repository.NameExistsAsync(dto.Name, userId, null, Arg.Any<CancellationToken>()).Returns(true);

        // Act & Assert
        await Assert.ThrowsAsync<ConflictException>(() => sut.CreateAsync(dto, userId));
        repository.DidNotReceive().Add(Arg.Any<Exercise>());
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_ValidData_AddsAndSaves()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var dto = new CreateExerciseDto { Name = " Тестовое упражнение " };
        repository.NameExistsAsync(dto.Name, userId, null, Arg.Any<CancellationToken>()).Returns(false);

        // Act
        var result = await sut.CreateAsync(dto, userId);

        // Assert
        repository.Received().Add(Arg.Is<Exercise>(e => e.UserId == userId && e.Name == "Тестовое упражнение"));
        await unitOfWork.Received().SaveChangesAsync(Arg.Any<CancellationToken>());
        Assert.Equal("Тестовое упражнение", result.Name);
    }

    [Fact]
    public async Task GetByIdAsync_ExerciseNotFound_ThrowsNotFound()
    {
        // Arrange
        var exerciseId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        repository.GetAvailableByIdAsync(exerciseId, userId, Arg.Any<CancellationToken>()).Returns((Exercise?)null);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => sut.GetByIdAsync(exerciseId, userId));
    }

    [Fact]
    public async Task GetByIdAsync_ExerciseExists_ReturnsDto()
    {
        // Arrange
        var exerciseId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var exercise = new Exercise { ExerciseId = exerciseId, Name = "Тестовое упражнение", Type = ExerciseType.Accessory, Description = "Тестовое описание"};
        repository.GetAvailableByIdAsync(exerciseId, userId, Arg.Any<CancellationToken>()).Returns(exercise);

        // Act
        var result = await sut.GetByIdAsync(exerciseId, userId);

        // Assert
        Assert.Equal("Тестовое упражнение", result.Name);
        Assert.Equal("Тестовое описание", result.Description);
        Assert.Equal(ExerciseType.Accessory, result.Type);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsMappedExercises()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var pagination = new PaginationParamsDto {  Page = 1, PageSize = 6 };
        var exercises = new List<Exercise>
        {
            new Exercise { Name = "Тестовое упражнение 1" },
            new Exercise { Name = "Тестовое упражнение 2" }
        };

        repository.GetPagedAvailableAsync(userId, 1, 6, Arg.Any<CancellationToken>()).Returns((exercises, 2));

        // Act
        var result = await sut.GetAllAsync(userId, pagination);

        // Assert
        Assert.Equal(2, result.Items.Count);
        Assert.Equal("Тестовое упражнение 1", result.Items[0].Name);
        Assert.Equal("Тестовое упражнение 2", result.Items[1].Name);
        Assert.Equal(1, result.Page);
        Assert.Equal(6, result.PageSize);
        Assert.Equal(2, result.TotalCount);
    }

    [Fact]
    public async Task GetAllAsync_SecondPage_PassesPagingToRepository()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var pagination = new PaginationParamsDto {  Page = 2, PageSize = 3 };
        var exercises = new List<Exercise>
        {
            new Exercise { Name = "Тестовое упражнение 1" },
            new Exercise { Name = "Тестовое упражнение 2" }
        };

        repository.GetPagedAvailableAsync(userId, 2, 3, Arg.Any<CancellationToken>()).Returns((exercises, 5));

        // Act
        var result = await sut.GetAllAsync(userId, pagination);

        // Assert
        Assert.Equal(2, result.Items.Count);
        Assert.Equal(2, result.Page);
        Assert.Equal(3, result.PageSize);
        Assert.Equal(5, result.TotalCount);
    }
}
