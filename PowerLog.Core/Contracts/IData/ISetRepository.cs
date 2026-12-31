using PowerLog.Core.Models;

namespace PowerLog.Core.Contracts.IData;

public interface ISetRepository : IBaseWriteRepository<Set>
{
    Task<Set?> GetByIdAsync(Guid id, Guid workoutExerciseId, Guid workoutId, Guid userId, CancellationToken cancellationToken);
}
