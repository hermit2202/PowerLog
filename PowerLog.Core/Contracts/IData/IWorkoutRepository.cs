using PowerLog.Core.Models;

namespace PowerLog.Core.Contracts.IData;

public interface IWorkoutRepository : IBaseWriteRepository<Workout>
{
    Task<Workout?> GetByIdWithDetailsAsync(Guid id, Guid userId, CancellationToken cancellationToken);
    Task<(IReadOnlyList<Workout> Items, int TotalCount)> GetPagedByUserIdAsync(Guid userId, int page, int pageSize, CancellationToken cancellationToken);
}
