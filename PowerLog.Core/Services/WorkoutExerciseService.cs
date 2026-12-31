using AutoMapper;
using PowerLog.Core.Contracts.IData;
using PowerLog.Core.Contracts.IServices;
using PowerLog.Core.DTOs.WorkoutExercise;
using PowerLog.Core.Exceptions;
using PowerLog.Core.Models;

namespace PowerLog.Core.Services;

public class WorkoutExerciseService : IWorkoutExerciseService
{
    private readonly IWorkoutRepository workoutRepository;
    private readonly IExerciseRepository exerciseRepository;
    private readonly IWorkoutExerciseRepository repository;
    private readonly IUnitOfWork unitOfWork;
    private readonly IMapper mapper;

    public WorkoutExerciseService(
        IWorkoutRepository workoutRepository,
        IExerciseRepository exerciseRepository,
        IWorkoutExerciseRepository repository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        this.workoutRepository = workoutRepository;
        this.exerciseRepository = exerciseRepository;
        this.repository = repository;
        this.unitOfWork = unitOfWork;
        this.mapper = mapper;
    }

    public async Task<WorkoutExerciseDto> AddAsync(Guid workoutId, CreateWorkoutExerciseDto dto, Guid userId, CancellationToken cancellationToken = default)
    {
        var workout = await workoutRepository.GetByIdWithDetailsAsync(workoutId, userId, cancellationToken);
        if (workout == null)
        {
            throw new NotFoundException("Такая тренировка не найдена.");
        }

        var exercise = await exerciseRepository.GetAvailableByIdAsync(dto.ExerciseId, userId, cancellationToken);
        if (exercise == null)
        {
            throw new NotFoundException("Такое упражнение не найдено.");
        }

        var workoutExercise = new WorkoutExercise
        {
            WorkoutId = workoutId,
            ExerciseId = dto.ExerciseId,
            Order = workout.WorkoutExercises.Select(we => we.Order).DefaultIfEmpty(0).Max() + 1,
            Sets = dto.Sets.Select((set, index) => new Set
            {
                SetNumber = index + 1,
                Weight = set.Weight,
                Reps = set.Reps,
                Rpe = set.Rpe
            }).ToList()
        };

        repository.Add(workoutExercise);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return mapper.Map<WorkoutExerciseDto>(workoutExercise);
    }

    public async Task DeleteAsync(Guid workoutId, Guid id, Guid userId, CancellationToken cancellationToken = default)
    {
        var workout = await workoutRepository.GetByIdWithDetailsAsync(workoutId, userId, cancellationToken);
        if (workout == null)
        {
            throw new NotFoundException("Такая тренировка не найдена.");
        }

        var workoutExercise = workout.WorkoutExercises
            .FirstOrDefault(we => we.WorkoutExerciseId == id);

        if (workoutExercise == null)
        {
            throw new NotFoundException("В этой тренировке нет такого упражнения.");
        }

        repository.Delete(workoutExercise);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
