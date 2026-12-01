using System.Threading;
using System.Threading.Tasks;

namespace Members.Application.Interfaces.Repositories;

/// <summary>
/// Persists pending entity and transactional outbox changes in a single database transaction.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
