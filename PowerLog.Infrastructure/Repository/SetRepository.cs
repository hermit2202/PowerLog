using Microsoft.EntityFrameworkCore;
using PowerLog.Core.Contracts.IData;
using PowerLog.Core.Models;
using PowerLog.Infrastructure.Persistence;

namespace PowerLog.Infrastructure.Repository;

public class SetRepository : BaseWriteRepository<Set>, ISetRepository
{
    private readonly IReader reader;

    public SetRepository(IWriter writer, IReader reader) : base(writer)
    {
        this.reader = reader;
    }

    public async Task<Set?> GetByIdAsync(Guid id, Guid workoutExerciseId, Guid workoutId, Guid userId, CancellationToken cancellationToken)
    {
        return await reader.Read<Set>()
            .FirstOrDefaultAsync(s => s.SetId == id
                                      && s.WorkoutExerciseId == workoutExerciseId
                                      && s.WorkoutExercise!.WorkoutId == workoutId
                                      && s.WorkoutExercise.Workout!.UserId == userId,
                cancellationToken);
    }
}
