using PowerLog.Core.DTOs.WorkoutExercise;

namespace PowerLog.Core.Contracts.IServices
{
    public interface IWorkoutExerciseService
    {
        Task<WorkoutExerciseDto> AddAsync(Guid workoutId, CreateWorkoutExerciseDto dto, Guid userId, CancellationToken cancellationToken = default);
        Task DeleteAsync(Guid workoutId, Guid id, Guid userId, CancellationToken cancellationToken = default);
    }
}

