using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Hosting;

namespace Hydra.Infrastructure.Logs
{
    /// <summary>
    /// Drains captured console log entries from ConsoleLogStore and broadcasts batches over SignalR.
    /// </summary>
    public sealed class ConsoleLogBroadcastService : BackgroundService
    {
        private readonly IHubContext<ConsoleLogHub> _hubContext;

        public ConsoleLogBroadcastService(IHubContext<ConsoleLogHub> hubContext)
        {
            _hubContext = hubContext;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var reader = ConsoleLogStore.Reader;
            var batch = new List<ConsoleLogEntry>(64);

            try
            {
                while (await reader.WaitToReadAsync(stoppingToken))
                {
                    batch.Clear();

                    while (batch.Count < 64 && reader.TryRead(out var entry))
                    {
                        batch.Add(entry);
                    }

                    if (batch.Count == 0)
                    {
                        continue;
                    }

                    // Coalesce burst lines emitted within the same request tick
                    if (batch.Count < 64)
                    {
                        await Task.Delay(35, stoppingToken);
                        while (batch.Count < 64 && reader.TryRead(out var more))
                        {
                            batch.Add(more);
                        }
                    }

                    ConsoleLogStore.SuppressCapture = true;
                    try
                    {
                        await _hubContext.Clients
                            .Group(ConsoleLogHub.GroupName)
                            .SendAsync("ReceiveLogs", batch.ToArray(), stoppingToken);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }
                    catch
                    {
                        // Never allow hub broadcast exceptions to crash host or recurse into console logs
                    }
                    finally
                    {
                        ConsoleLogStore.SuppressCapture = false;
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Normal shutdown
            }
        }
    }
}
