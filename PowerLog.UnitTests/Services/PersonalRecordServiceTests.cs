using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using PowerLog.Core.Contracts.Common;
using PowerLog.Core.Contracts.IData;
using PowerLog.Core.DTOs.Common;
using PowerLog.Core.DTOs.PersonalRecord;
using PowerLog.Core.Exceptions;
using PowerLog.Core.Models;
using PowerLog.Core.Services;
using PowerLog.Core.Services.AutoMapper;
using Xunit;

namespace PowerLog.UnitTests.Services;

public class PersonalRecordServiceTests
{
    private readonly PersonalRecordService sut;
    private readonly IPersonalRecordRepository personalRecordRepository = Substitute.For<IPersonalRecordRepository>();
    private readonly IUnitOfWork unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IExerciseRepository exerciseRepository = Substitute.For<IExerciseRepository>();
    private readonly IDateTimeProvider dateTimeProvider = Substitute.For<IDateTimeProvider>();

    public PersonalRecordServiceTests()
    {
        var mapperConfig = new MapperConfiguration(
            cfg => cfg.AddProfile<MappingProfile>(),
            NullLoggerFactory.Instance);
        var mapper = mapperConfig.CreateMapper();

        sut = new PersonalRecordService(personalRecordRepository, unitOfWork, mapper,
            exerciseRepository, dateTimeProvider);
    }

    [Fact]
    public async Task GetAllPersonalRecordsAsync_ReturnsMappedPersonalRecords()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var exerciseId = Guid.NewGuid();
        var pagination = new PaginationParamsDto { Page = 1, PageSize = 6 };
        var personalRecords = new List<PersonalRecord>
        {
            new PersonalRecord { ExerciseId = exerciseId, Weight = 150, Reps = 20 },
            new PersonalRecord { ExerciseId = exerciseId, Weight = 200, Reps = 10 }
        };

        personalRecordRepository.GetPagedAsync(userId, exerciseId, 1, 6, Arg.Any<CancellationToken>())
            .Returns((personalRecords, 2));

        // Act
        var result = await sut.GetAllPersonalRecordsAsync(userId, exerciseId, pagination);

        // Assert
        Assert.Equal(2, result.Items.Count);
        Assert.Equal(150, result.Items[0].Weight);
        Assert.Equal(200, result.Items[1].Weight);
        Assert.Equal(20, result.Items[0].Reps);
        Assert.Equal(10, result.Items[1].Reps);
        Assert.Equal(1, result.Page);
        Assert.Equal(6, result.PageSize);
        Assert.Equal(2, result.TotalCount);
    }

    [Fact]
    public async Task GetAllPersonalRecordsAsync_WithoutExerciseId_PassesNullToRepository()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var pagination = new PaginationParamsDto { Page = 2, PageSize = 3 };
        var personalRecords = new List<PersonalRecord>
        {
            new PersonalRecord { ExerciseId = Guid.NewGuid(), Weight = 150, Reps = 20 },
            new PersonalRecord { ExerciseId = Guid.NewGuid(), Weight = 200, Reps = 10 }
        };

        personalRecordRepository.GetPagedAsync(userId, null, 2, 3, Arg.Any<CancellationToken>())
            .Returns((personalRecords, 5));

        // Act
        var result = await sut.GetAllPersonalRecordsAsync(userId, null, pagination);

        // Assert
        Assert.Equal(2, result.Items.Count);
        Assert.Equal(150, result.Items[0].Weight);
        Assert.Equal(200, result.Items[1].Weight);
        Assert.Equal(20, result.Items[0].Reps);
        Assert.Equal(10, result.Items[1].Reps);
        Assert.Equal(2, result.Page);
        Assert.Equal(3, result.PageSize);
        Assert.Equal(5, result.TotalCount);
    }

    [Fact]
    public async Task GetPersonalRecordByIdAsync_PersonalRecordNotFound_ThrowsNotFound()
    {
        // Arrange
        var id = Guid.NewGuid();
        var userId = Guid.NewGuid();
        personalRecordRepository.GetByIdAsync(id, userId, Arg.Any<CancellationToken>()).Returns((PersonalRecord?)null);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => sut.GetPersonalRecordByIdAsync(id, userId));
    }

    [Fact]
    public async Task GetPersonalRecordByIdAsync_PersonalRecordExists_ReturnsDto()
    {
        // Arrange
        var id = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var personalRecord = new PersonalRecord { PersonalRecordId = id, Weight = 150, Reps = 20, Rpe = 8 };
        personalRecordRepository.GetByIdAsync(id, userId, Arg.Any<CancellationToken>()).Returns(personalRecord);

        // Act
        var result = await sut.GetPersonalRecordByIdAsync(id, userId);

        // Assert
        Assert.Equal(id, result.PersonalRecordId);
        Assert.Equal(150, result.Weight);
        Assert.Equal(20, result.Reps);
        Assert.Equal(8, result.Rpe);
    }

    [Fact]
    public async Task CreatePersonalRecordAsync_ExerciseNotAvailable_ThrowsNotFound()
    {
        // Arrange
        var exerciseId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var dto = new CreatePersonalRecordDto { ExerciseId = exerciseId, Weight = 150, Reps = 20 };
        exerciseRepository.GetAvailableByIdAsync(dto.ExerciseId, userId, Arg.Any<CancellationToken>()).Returns((Exercise?)null);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => sut.CreatePersonalRecordAsync(dto, userId));
        personalRecordRepository.DidNotReceive().Add(Arg.Any<PersonalRecord>());
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreatePersonalRecordAsync_ValidData_CreateAndSaves()
    {
        // Arrange
        var exerciseId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var dto = new CreatePersonalRecordDto { ExerciseId = exerciseId, Weight = 150, Reps = 20, Rpe = 8 };
        var exercise = new Exercise { ExerciseId = exerciseId };
        var now = new DateTime(2026, 01, 01, 10, 0, 0, DateTimeKind.Utc);
        dateTimeProvider.UtcNow.Returns(now);
        exerciseRepository.GetAvailableByIdAsync(dto.ExerciseId, userId, Arg.Any<CancellationToken>()).Returns(exercise);

        // Act
        var result = await sut.CreatePersonalRecordAsync(dto, userId);

        // Assert
        Assert.Equal(dto.ExerciseId, result.ExerciseId);
        Assert.Equal(dto.Weight, result.Weight);
        Assert.Equal(dto.Reps, result.Reps);
        Assert.Equal(dto.Rpe, result.Rpe);
        Assert.Equal(now, result.RecordDate);
        personalRecordRepository.Received().Add(Arg.Is<PersonalRecord>(p =>
            p.UserId == userId &&
            p.ExerciseId == dto.ExerciseId &&
            p.RecordDate == now));
        await unitOfWork.Received().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdatePersonalRecordAsync_PersonalRecordNotFound_ThrowsNotFound()
    {
        // Arrange
        var id = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var dto = new UpdatePersonalRecordDto { Weight = 200, Reps = 10, Rpe = 8 };
        personalRecordRepository.GetByIdAsync(id, userId, Arg.Any<CancellationToken>()).Returns((PersonalRecord?)null);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => sut.UpdatePersonalRecordAsync(dto, id, userId));
        personalRecordRepository.DidNotReceive().Update(Arg.Any<PersonalRecord>());
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdatePersonalRecordAsync_ValidData_UpdatesAndSaves()
    {
        // Arrange
        var id = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var exerciseId = Guid.NewGuid();
        var now = new DateTime(2026, 01, 01, 10, 0, 0, DateTimeKind.Utc);
        var personalRecord = new PersonalRecord
        {
            PersonalRecordId = id,
            ExerciseId = exerciseId,
            UserId = userId,
            Weight = 150,
            Reps = 20,
            Rpe = 6,
            RecordDate = now
        };
        var dto = new UpdatePersonalRecordDto { Weight = 200, Reps = 10, Rpe = 8 };
        personalRecordRepository.GetByIdAsync(id, userId, Arg.Any<CancellationToken>()).Returns(personalRecord);

        // Act
        var result = await sut.UpdatePersonalRecordAsync(dto, id, userId);

        // Assert
        Assert.Equal(id, result.PersonalRecordId);
        Assert.Equal(userId, result.UserId);
        Assert.Equal(exerciseId, result.ExerciseId);
        Assert.Equal(200, result.Weight);
        Assert.Equal(10, result.Reps);
        Assert.Equal(8, result.Rpe);
        Assert.Equal(now, result.RecordDate);
        personalRecordRepository.Received().Update(personalRecord);
        await unitOfWork.Received().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeletePersonalRecordAsync_PersonalRecordNotFound_ReturnsFalse()
    {
        // Arrange
        var id = Guid.NewGuid();
        var userId = Guid.NewGuid();
        personalRecordRepository.GetByIdAsync(id, userId, Arg.Any<CancellationToken>()).Returns((PersonalRecord?)null);

        // Act
        var result = await sut.DeletePersonalRecordAsync(id, userId);

        // Assert
        Assert.False(result);
        personalRecordRepository.DidNotReceive().Delete(Arg.Any<PersonalRecord>());
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeletePersonalRecordAsync_PersonalRecordExists_DeletesAndReturnsTrue()
    {
        // Arrange
        var id = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var personalRecord = new PersonalRecord { PersonalRecordId = id };
        personalRecordRepository.GetByIdAsync(id, userId, Arg.Any<CancellationToken>()).Returns(personalRecord);

        // Act
        var result = await sut.DeletePersonalRecordAsync(id, userId);

        // Assert
        Assert.True(result);
        personalRecordRepository.Received().Delete(personalRecord);
        await unitOfWork.Received().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
