using Microsoft.EntityFrameworkCore;
using Npgsql;
using PowerLog.Core.Contracts.IData;
using PowerLog.Core.Exceptions; // Путь к твоему IUnitOfWork

namespace PowerLog.Infrastructure.Persistence;

/// <summary>
/// Реализация паттерна Unit of Work для сохранения изменений
/// </summary>
public class UnitOfWork : IUnitOfWork
{
    private readonly PowerLogContext context;

    public UnitOfWork(PowerLogContext context)
    {
        this.context = context;
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation})
        {
            throw new ConflictException("Запись с такими данными уже существует.");
        }
    }
}
