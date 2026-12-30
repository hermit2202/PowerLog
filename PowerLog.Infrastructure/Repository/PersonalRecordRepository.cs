using Microsoft.EntityFrameworkCore;
using PowerLog.Core.Contracts.IData;
using PowerLog.Core.Models;
using PowerLog.Infrastructure.Persistence;

namespace PowerLog.Infrastructure.Repository;

public class PersonalRecordRepository : BaseWriteRepository<PersonalRecord>, IPersonalRecordRepository
{
    private readonly IReader reader;

    public PersonalRecordRepository(IWriter writer, IReader reader) : base(writer)
    {
        this.reader = reader;
    }

    public async Task<(IReadOnlyList<PersonalRecord> Items, int TotalCount)> GetPagedAsync(Guid userId,
        Guid? exerciseId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = reader.Read<PersonalRecord>()
            .Where(pr => pr.UserId == userId);

        if (exerciseId.HasValue)
        {
            query = query.Where(pr => pr.ExerciseId == exerciseId);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(pr => pr.RecordDate)
            .ThenByDescending(pr => pr.PersonalRecordId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<PersonalRecord?> GetByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        return await reader.Read<PersonalRecord>()
            .FirstOrDefaultAsync(pr => pr.PersonalRecordId == id && pr.UserId == userId, cancellationToken);
    }
}
