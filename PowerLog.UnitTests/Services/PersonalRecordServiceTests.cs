using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using PowerLog.Core.Contracts.Common;
using PowerLog.Core.Contracts.IData;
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


        // Act


        // Assert


    }

    [Fact]
    public async Task GetPersonalRecordByIdAsync_PersonalRecordNotFound_ThrowsNotFound()
    {
        // Arrange


        // Act & Assert


    }

    [Fact]
    public async Task GetPersonalRecordByIdAsync_PersonalRecordExists_ReturnsDto()
    {
        // Arrange


        // Act


        // Assert


    }

    [Fact]
    public async Task CreatePersonalRecordAsync_ExerciseNotAvailable_ThrowsNotFound()
    {
        // Arrange


        // Act & Assert


    }

    [Fact]
    public async Task CreatePersonalRecordAsync_ValidData_CreateAndSaves()
    {
        // Arrange


        // Act


        // Assert


    }

    [Fact]
    public async Task UpdatePersonalRecordAsync_PersonalRecordNotFound_ThrowsNotFound()
    {
        // Arrange


        // Act & Assert


    }

    [Fact]
    public async Task UpdatePersonalRecordAsync_ValidData_UpdatesAndSaves()
    {
        // Arrange


        // Act


        // Assert


    }

    [Fact]
    public async Task DeletePersonalRecordAsync_PersonalRecordNotFound_ReturnsFalse()
    {
        // Arrange


        // Act


        // Assert


    }

    [Fact]
    public async Task DeletePersonalRecordAsync_PersonalRecordExists_DeletesAndReturnsTrue()
    {
        // Arrange


        // Act


        // Assert


    }
}
