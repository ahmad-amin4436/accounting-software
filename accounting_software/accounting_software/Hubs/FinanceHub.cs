using Microsoft.AspNetCore.SignalR;

namespace accounting_software.Hubs;

/// <summary>
/// Real-time channel for the dashboard and notification center. The server
/// pushes "MetricUpdated" and "Notification" messages; clients subscribe in
/// site.js. A background service simulates live activity for the demo.
/// </summary>
public class FinanceHub : Hub
{
    public async Task Ping() => await Clients.Caller.SendAsync("Pong", DateTime.UtcNow);
}
