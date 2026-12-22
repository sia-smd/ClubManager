using Microsoft.EntityFrameworkCore;

namespace pool.Services;

public class ChatSyncRetryWorker : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMinutes(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ChatSyncRetryWorker> _logger;

    public ChatSyncRetryWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<ChatSyncRetryWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var chat = scope.ServiceProvider.GetRequiredService<ChatIntegrationService>();
                var provisioning = scope.ServiceProvider.GetRequiredService<ChatClubProvisioningService>();
                await chat.EnqueueMissingChatSyncJobsAsync(stoppingToken);
                await chat.ProcessPendingChatSyncJobsAsync(stoppingToken);
                await provisioning.ProvisionCompaniesWithChatSubscriptionAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Chat sync retry worker failed");
            }

            try
            {
                await Task.Delay(PollInterval, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }
}