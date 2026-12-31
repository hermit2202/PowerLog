using Microsoft.EntityFrameworkCore;
using PowerLog.Core.Contracts.IData;
using PowerLog.Core.Models;
using PowerLog.Infrastructure.Persistence;

namespace PowerLog.Infrastructure.Repository;

public class WorkoutRepository : BaseWriteRepository<Workout>, IWorkoutRepository
{
    private readonly IReader reader;

    public WorkoutRepository(IWriter writer, IReader reader) : base(writer)
    {
        this.reader = reader;
    }

    public async Task<Workout?> GetByIdWithDetailsAsync(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        return await reader.Read<Workout>()
            .Include(w => w.WorkoutExercises.OrderBy(we => we.Order))
            .ThenInclude(we => we.Sets!.OrderBy(s => s.SetNumber))
            .FirstOrDefaultAsync(w => w.WorkoutId == id && w.UserId == userId, cancellationToken);
    }

    public async Task<(IReadOnlyList<Workout> Items, int TotalCount)> GetPagedByUserIdAsync(Guid userId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = reader.Read<Workout>()
            .Where(w => w.UserId == userId);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(w => w.Planned)
            .ThenByDescending(w => w.WorkoutId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }
}
