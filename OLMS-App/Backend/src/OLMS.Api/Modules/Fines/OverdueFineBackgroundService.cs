namespace OLMS.Api.Modules.Fines;

public sealed class OverdueFineBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _config;
    private readonly ILogger<OverdueFineBackgroundService> _logger;

    public OverdueFineBackgroundService(
        IServiceScopeFactory scopeFactory,
        IConfiguration config,
        ILogger<OverdueFineBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _config = config;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // NFR-8 & FIN-4: Catch up immediately on startup in case prior runs were missed
        if (_config.GetValue<bool>("OverdueJob:RunOnStartup", true))
        {
            await RunOnceSafeAsync(stoppingToken);
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = CalculateDelayUntilNextRun();
            _logger.LogInformation("Next overdue fine calculation scheduled in {Delay}.", delay);

            try
            {
                await Task.Delay(delay, stoppingToken);
            }
            catch (TaskCanceledException)
            {
                break;
            }

            await RunOnceSafeAsync(stoppingToken);
        }
    }

    private async Task RunOnceSafeAsync(CancellationToken ct)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var fineService = scope.ServiceProvider.GetRequiredService<IFineService>();
            var summary = await fineService.RunDailyOverdueJobAsync(ct: ct);
            _logger.LogInformation(
                "Overdue fine job completed for {Date}: checked={Checked}, created={Created}, updated={Updated}.",
                summary.RunDate, summary.OverdueLoansChecked, summary.FinesCreated, summary.FinesUpdated);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Overdue fine calculation job failed. Next run will automatically catch up.");
        }
    }

    private TimeSpan CalculateDelayUntilNextRun()
    {
        var hour = _config.GetValue<int>("OverdueJob:RunHourUtc", 0);
        var minute = _config.GetValue<int>("OverdueJob:RunMinuteUtc", 5);
        var now = DateTime.UtcNow;
        var next = new DateTime(now.Year, now.Month, now.Day, hour, minute, 0, DateTimeKind.Utc);
        if (next <= now)
            next = next.AddDays(1);
        return next - now;
    }
}
