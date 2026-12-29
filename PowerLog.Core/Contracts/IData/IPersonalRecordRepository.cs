using PowerLog.Core.Models;

namespace PowerLog.Core.Contracts.IData;

public interface IPersonalRecordRepository : IBaseWriteRepository<PersonalRecord>
{
    Task<(IReadOnlyList<PersonalRecord> Items, int TotalCount)> GetPagedAsync(
        Guid userId, Guid? exerciseId, int page, int pageSize, CancellationToken cancellationToken);
    Task<PersonalRecord?> GetByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken);
}
