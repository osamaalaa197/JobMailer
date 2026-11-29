using JobMailer.Business.Abstractions;
using JobMailer.Business.Models;
using JobMailer.Data.Entities;
using JobMailer.Data.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace JobMailer.Api.Services;

public sealed class ScheduledEmailDispatcherHostedService(
    IServiceScopeFactory scopeFactory,
    ILogger<ScheduledEmailDispatcherHostedService> logger) : BackgroundService
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Give the database initializer a moment to finish on startup.
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            await _gate.WaitAsync(stoppingToken);
            try
            {
                await DispatchDueAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Scheduled email dispatch loop failed.");
            }
            finally
            {
                _gate.Release();
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private async Task DispatchDueAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IScheduledEmailRepository>();
        var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();

        var due = await repository.GetDueAsync(DateTime.UtcNow, cancellationToken);
        if (due.Count == 0)
        {
            return;
        }

        foreach (var scheduled in due)
        {
            try
            {
                var request = new SendEmailRequest(
                    scheduled.ProfileId,
                    scheduled.ToEmail,
                    scheduled.Subject,
                    scheduled.Body,
                    scheduled.Company,
                    scheduled.JobTitle);

                await emailService.SendAsync(scheduled.UserId, request, cancellationToken);
                await repository.DeleteAsync(scheduled.Id, cancellationToken);
                await repository.SaveChangesAsync(cancellationToken);

                logger.LogInformation("Scheduled email {Id} sent for user {UserId}.", scheduled.Id, scheduled.UserId);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to send scheduled email {Id}.", scheduled.Id);
                await repository.UpdateStatusAsync(scheduled.Id, "Failed", ex.Message, cancellationToken);
                await repository.SaveChangesAsync(cancellationToken);
            }
        }
    }
}
