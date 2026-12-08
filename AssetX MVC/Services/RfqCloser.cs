namespace AssetX_MVC.Services
{
    public class RfqCloser : BackgroundService
    {
        private static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);

        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<RfqCloser> _logger;

        public RfqCloser(IServiceScopeFactory scopes, ILogger<RfqCloser> logger)
        {
            _scopes = scopes;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(Interval);
            do
            {
                try
                {
                    using var scope = _scopes.CreateScope();
                    var rfqs = scope.ServiceProvider.GetRequiredService<RfqService>();
                    var expired = await rfqs.ExpireDueAsync();
                    if (expired > 0) _logger.LogInformation("Expired {Count} requests for quotes", expired);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Request for quotes check failed");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
    }
}
