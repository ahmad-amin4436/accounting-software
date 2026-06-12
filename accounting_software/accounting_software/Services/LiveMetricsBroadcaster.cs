using accounting_software.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace accounting_software.Services;

/// <summary>
/// Background service that periodically pushes simulated live metrics and
/// notifications over SignalR so the dashboard "feels alive" in the demo.
/// In a real system these would fire on actual ledger postings.
/// </summary>
public class LiveMetricsBroadcaster : BackgroundService
{
    private readonly IHubContext<FinanceHub> _hub;
    private readonly Random _rng = new();

    private static readonly string[] Activities =
    {
        "New sales invoice INV-{0} posted",
        "Payment received from customer — ${0:N0}",
        "Journal entry JE-2026-{0} approved by Finance Manager",
        "Bank reconciliation completed for Operating Account",
        "Vendor bill BILL-{0} scheduled for payment",
        "Expense claim EXP-{0} awaiting your approval"
    };

    public LiveMetricsBroadcaster(IHubContext<FinanceHub> hub) => _hub = hub;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Give the app a moment to finish starting up before broadcasting.
        try { await Task.Delay(TimeSpan.FromSeconds(8), stoppingToken); }
        catch (TaskCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var cashDelta = _rng.Next(-4000, 9000);
                await _hub.Clients.All.SendAsync("MetricUpdated", new
                {
                    metric = "cashFlow",
                    delta = cashDelta,
                    timestamp = DateTime.UtcNow
                }, stoppingToken);

                var template = Activities[_rng.Next(Activities.Length)];
                var message = string.Format(template, _rng.Next(1000, 9999));
                await _hub.Clients.All.SendAsync("Notification", new
                {
                    message,
                    level = cashDelta < 0 ? "warning" : "info",
                    timestamp = DateTime.UtcNow
                }, stoppingToken);

                await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
            }
            catch (TaskCanceledException) { break; }
            catch
            {
                // Never let the demo broadcaster crash the host.
                await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
            }
        }
    }
}
