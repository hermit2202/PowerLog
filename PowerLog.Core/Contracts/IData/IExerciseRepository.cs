using PowerLog.Core.Models;

namespace PowerLog.Core.Contracts.IData;

public interface IExerciseRepository : IBaseWriteRepository<Exercise>
{
    Task<(IReadOnlyList<Exercise> Items, int TotalCount)> GetPagedAvailableAsync(Guid userId, int page, int pageSize, CancellationToken cancellationToken);
    Task<Exercise?> GetAvailableByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken);
    Task<bool> NameExistsAsync(string name, Guid userId, Guid? excludeId, CancellationToken cancellationToken);
    Task<bool> IsUsedAsync(Guid id, CancellationToken cancellationToken);
}
