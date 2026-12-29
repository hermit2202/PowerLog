using Microsoft.EntityFrameworkCore;
using PowerLog.Core.Contracts.IData;
using PowerLog.Core.Models;
using PowerLog.Infrastructure.Persistence;

namespace PowerLog.Infrastructure.Repository;

public class ExerciseRepository : BaseWriteRepository<Exercise>, IExerciseRepository
{
    private readonly IReader reader;

    private IQueryable<Exercise> Available(Guid userId)
    {
        return reader.Read<Exercise>()
            .Where(e => (e.UserId == null || e.UserId == userId) && !e.IsDeleted);
    }

    public ExerciseRepository(IWriter writer, IReader reader) : base(writer)
    {
        this.reader = reader;
    }

    public async Task<(IReadOnlyList<Exercise> Items, int TotalCount)> GetPagedAvailableAsync(Guid userId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = Available(userId);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(e => e.Name)
            .ThenBy(e => e.ExerciseId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<Exercise?> GetAvailableByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        return await Available(userId)
            .FirstOrDefaultAsync(e => e.ExerciseId == id, cancellationToken);
    }

    public async Task<bool> NameExistsAsync(string name, Guid userId, Guid? excludeId, CancellationToken cancellationToken)
    {
        var normalized = name.Trim().ToLower();

        return await Available(userId)
            .AnyAsync(e => e.Name.Trim().ToLower() == normalized
                && (excludeId == null || e.ExerciseId != excludeId),
                cancellationToken);
    }

    public async Task<bool> IsUsedAsync(Guid id, CancellationToken cancellationToken)
    {
        var hasRecords = await reader.Read<PersonalRecord>()
            .AnyAsync(pr => pr.ExerciseId == id, cancellationToken);

        if (hasRecords)
        {
            return true;
        }

        return await reader.Read<WorkoutExercise>()
            .AnyAsync(we => we.ExerciseId == id, cancellationToken);
    }
}
