using AutoMapper;
using PowerLog.Core.Contracts.IData;
using PowerLog.Core.Contracts.IServices;
using PowerLog.Core.DTOs.Set;
using PowerLog.Core.Exceptions;
using PowerLog.Core.Models;

namespace PowerLog.Core.Services;

public class SetService : ISetService
{
    private readonly IWorkoutRepository workoutRepository;
    private readonly ISetRepository setRepository;
    private readonly IUnitOfWork unitOfWork;
    private readonly IMapper mapper;

    public SetService(
        IWorkoutRepository workoutRepository,
        ISetRepository setRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        this.workoutRepository = workoutRepository;
        this.setRepository = setRepository;
        this.unitOfWork = unitOfWork;
        this.mapper = mapper;
    }

    public async Task<SetDto> AddAsync(Guid workoutId, Guid workoutExerciseId, CreateSetDto dto, Guid userId, CancellationToken cancellationToken = default)
    {
        var workout = await workoutRepository.GetByIdWithDetailsAsync(workoutId, userId, cancellationToken);
        if (workout == null)
        {
            throw new NotFoundException("Такая тренировка не найдена");
        }

        var workoutExercise = workout.WorkoutExercises
            .FirstOrDefault(we => we.WorkoutExerciseId == workoutExerciseId);
        if (workoutExercise == null)
        {
            throw new NotFoundException("В этой тренировке нет такого упражнения");
        }

        var set = new Set
        {
            WorkoutExerciseId = workoutExerciseId,
            SetNumber = (workoutExercise.Sets ?? []).Select(s => s.SetNumber).DefaultIfEmpty(0).Max() + 1,
            Weight = dto.Weight,
            Reps = dto.Reps,
            Rpe = dto.Rpe
        };

        setRepository.Add(set);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return mapper.Map<SetDto>(set);
    }

    public async Task<SetDto> UpdateAsync(Guid workoutId, Guid workoutExerciseId, Guid id, UpdateSetDto dto, Guid userId, CancellationToken cancellationToken = default)
    {
        var set = await setRepository.GetByIdAsync(id, workoutExerciseId, workoutId, userId, cancellationToken);
        if (set == null)
        {
            throw new NotFoundException("Такой подход не найден.");
        }

        set.Weight = dto.Weight;
        set.Reps = dto.Reps;
        set.Rpe = dto.Rpe;

        setRepository.Update(set);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return mapper.Map<SetDto>(set);
    }

    public async Task DeleteAsync(Guid workoutId, Guid workoutExerciseId, Guid id, Guid userId, CancellationToken cancellationToken = default)
    {
        var set = await setRepository.GetByIdAsync(id, workoutExerciseId, workoutId, userId, cancellationToken);
        if (set == null)
        {
            throw new NotFoundException("Такой подход не найден.");
        }

        setRepository.Delete(set);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
