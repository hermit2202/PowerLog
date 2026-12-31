using PowerLog.Core.DTOs.Set;

namespace PowerLog.Core.Contracts.IServices
{
    public interface ISetService
    {
        Task<SetDto> AddAsync(Guid workoutId, Guid workoutExerciseId, CreateSetDto dto, Guid userId, CancellationToken cancellationToken = default);
        Task<SetDto> UpdateAsync(Guid workoutId, Guid workoutExerciseId, Guid id, UpdateSetDto dto, Guid userId, CancellationToken cancellationToken = default);
        Task DeleteAsync(Guid workoutId, Guid workoutExerciseId, Guid id, Guid userId, CancellationToken cancellationToken = default);
    }
}


