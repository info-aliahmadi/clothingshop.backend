using Hydra.Auth.Interface;
using Hydra.Kernel.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

namespace Hydra.Infrastructure.Logs
{
    [Authorize]
    public sealed class ConsoleLogHub : Hub
    {
        public const string GroupName = "ConsoleLogWatchers";
        public const string HubPath = "/hubs/logs";
        public const string LogsPermission = "SETTING.LOGS_MANAGEMENT";

        private readonly IPermissionChecker _permissionChecker;

        public ConsoleLogHub(IPermissionChecker permissionChecker)
        {
            _permissionChecker = permissionChecker;
        }

        public override async Task OnConnectedAsync()
        {
            if (!HasLogsPermission(Context.User, _permissionChecker))
            {
                Context.Abort();
                return;
            }

            await Groups.AddToGroupAsync(Context.ConnectionId, GroupName);

            var snapshot = ConsoleLogStore.GetSnapshot(limit: 500);
            ConsoleLogStore.SuppressCapture = true;
            try
            {
                await Clients.Caller.SendAsync("ReceiveSnapshot", snapshot);
            }
            finally
            {
                ConsoleLogStore.SuppressCapture = false;
            }

            await base.OnConnectedAsync();
        }

        public async Task ClearLogs()
        {
            if (!HasLogsPermission(Context.User, _permissionChecker))
            {
                Context.Abort();
                return;
            }

            ConsoleLogStore.Clear();

            ConsoleLogStore.SuppressCapture = true;
            try
            {
                await Clients.Group(GroupName).SendAsync("LogsCleared");
            }
            finally
            {
                ConsoleLogStore.SuppressCapture = false;
            }
        }

        private static bool HasLogsPermission(ClaimsPrincipal? user, IPermissionChecker permissionChecker)
        {
            var identityClaim = user?.FindFirst(CustomClaimTypes.Identity)?.Value;
            if (string.IsNullOrWhiteSpace(identityClaim) || !int.TryParse(identityClaim, out var userId))
            {
                return false;
            }

            return permissionChecker.IsAuthorized(userId, LogsPermission);
        }
    }
}
