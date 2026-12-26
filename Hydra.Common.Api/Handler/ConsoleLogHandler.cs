using Hydra.Infrastructure.Logs;
using Hydra.Kernel.GeneralModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace Hydra.Common.Api.Handler
{
    public static class ConsoleLogHandler
    {
        public static IResult GetConsoleLogs(
            [FromQuery] long afterId = 0,
            [FromQuery] string? search = null,
            [FromQuery] int limit = 500)
        {
            var items = ConsoleLogStore.GetSnapshot(afterId, search, limit);
            return Results.Ok(new Result<List<ConsoleLogEntry>>
            {
                Status = ResultStatusEnum.Succeeded,
                Data = items
            });
        }

        public static async Task<IResult> ClearConsoleLogs(
            IHubContext<ConsoleLogHub> hubContext)
        {
            ConsoleLogStore.Clear();

            ConsoleLogStore.SuppressCapture = true;
            try
            {
                await hubContext.Clients
                    .Group(ConsoleLogHub.GroupName)
                    .SendAsync("LogsCleared");
            }
            finally
            {
                ConsoleLogStore.SuppressCapture = false;
            }

            return Results.Ok(new Result<bool>
            {
                Status = ResultStatusEnum.Succeeded,
                Data = true,
                Message = "Console logs cleared."
            });
        }
    }
}
