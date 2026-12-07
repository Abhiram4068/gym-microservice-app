using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Notifications.Application.Interfaces;
using Notifications.Domain.Entities;

namespace Notifications.Infrastructure.Persistence.Repositories;

public class GymContactRepository : IGymContactRepository
{
    private readonly NotificationsDbContext _dbContext;

    public GymContactRepository(NotificationsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<GymContact?> GetByGymIdAsync(Guid gymId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.GymContacts
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.GymId == gymId, cancellationToken);
    }

    public async Task UpsertAsync(GymContact contact, CancellationToken cancellationToken = default)
    {
        var existing = await _dbContext.GymContacts
            .FirstOrDefaultAsync(x => x.GymId == contact.GymId, cancellationToken);

        if (existing is null)
        {
            await _dbContext.GymContacts.AddAsync(contact, cancellationToken);
        }
        else if (contact.UpdatedAtUtc >= existing.UpdatedAtUtc)
        {
            ApplyContactValues(existing, contact);
        }
        else
        {
            return;
        }

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (existing is null && IsUniqueConstraintViolation(ex))
        {
            _dbContext.Entry(contact).State = EntityState.Detached;

            var current = await _dbContext.GymContacts
                .FirstOrDefaultAsync(x => x.GymId == contact.GymId, cancellationToken);

            if (current is null)
            {
                throw;
            }

            if (contact.UpdatedAtUtc >= current.UpdatedAtUtc)
            {
                ApplyContactValues(current, contact);
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
        }
    }

    private static void ApplyContactValues(GymContact target, GymContact source)
    {
        target.GymName = source.GymName;
        target.GymEmail = source.GymEmail;
        target.OwnerName = source.OwnerName;
        target.OwnerEmail = source.OwnerEmail;
        target.UpdatedAtUtc = source.UpdatedAtUtc;
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        return exception.InnerException is SqlException sqlException
            && (sqlException.Number == 2627 || sqlException.Number == 2601);
    }
}
