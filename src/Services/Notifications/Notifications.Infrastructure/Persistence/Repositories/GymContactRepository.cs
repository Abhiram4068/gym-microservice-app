using System;
using System.Threading;
using System.Threading.Tasks;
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
        else
        {
            existing.GymName = contact.GymName;
            existing.GymEmail = contact.GymEmail;
            existing.OwnerName = contact.OwnerName;
            existing.OwnerEmail = contact.OwnerEmail;
            existing.UpdatedAtUtc = contact.UpdatedAtUtc;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
