using System.Threading;
using System.Threading.Tasks;
using Members.Application.Interfaces.Repositories;
using Members.Infrastructure.Data;

namespace Members.Infrastructure.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly MembersDbContext _context;

    public UnitOfWork(MembersDbContext context)
    {
        _context = context;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _context.SaveChangesAsync(cancellationToken);
    }
}
