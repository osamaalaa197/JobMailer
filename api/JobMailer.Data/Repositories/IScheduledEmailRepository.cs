using JobMailer.Data.Entities;

namespace JobMailer.Data.Repositories;

public interface IScheduledEmailRepository
{
    Task AddAsync(ScheduledEmail scheduledEmail, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ScheduledEmail>> GetDueAsync(DateTime nowUtc, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ScheduledEmail>> GetByUserIdAsync(int userId, CancellationToken cancellationToken = default);

    Task<ScheduledEmail?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task DeleteAsync(int id, CancellationToken cancellationToken = default);

    Task UpdateStatusAsync(int id, string status, string? error, CancellationToken cancellationToken = default);
}
