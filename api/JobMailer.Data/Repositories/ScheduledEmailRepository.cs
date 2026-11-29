using JobMailer.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace JobMailer.Data.Repositories;

public sealed class ScheduledEmailRepository(AppDbContext db) : IScheduledEmailRepository
{
    public async Task AddAsync(ScheduledEmail scheduledEmail, CancellationToken cancellationToken = default) =>
        await db.ScheduledEmails.AddAsync(scheduledEmail, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        db.SaveChangesAsync(cancellationToken);

    public async Task<IReadOnlyList<ScheduledEmail>> GetDueAsync(DateTime nowUtc, CancellationToken cancellationToken = default) =>
        await db.ScheduledEmails
            .Where(x => x.Status == "Pending" && x.ScheduledAt <= nowUtc)
            .OrderBy(x => x.ScheduledAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ScheduledEmail>> GetByUserIdAsync(int userId, CancellationToken cancellationToken = default) =>
        await db.ScheduledEmails
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderBy(x => x.ScheduledAt)
            .ToListAsync(cancellationToken);

    public async Task<ScheduledEmail?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        await db.ScheduledEmails.FindAsync(new object[] { id }, cancellationToken);

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await db.ScheduledEmails.FindAsync(new object[] { id }, cancellationToken);
        if (entity is not null)
        {
            db.ScheduledEmails.Remove(entity);
        }
    }

    public async Task UpdateStatusAsync(int id, string status, string? error, CancellationToken cancellationToken = default)
    {
        await db.ScheduledEmails
            .Where(x => x.Id == id)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(x => x.Status, status)
                    .SetProperty(x => x.Error, error),
                cancellationToken);
    }
}
