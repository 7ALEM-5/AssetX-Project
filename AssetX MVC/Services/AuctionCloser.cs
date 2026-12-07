namespace AssetX_MVC.Services
{
    public class AuctionCloser : BackgroundService
    {
        private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<AuctionCloser> _logger;

        public AuctionCloser(IServiceScopeFactory scopes, ILogger<AuctionCloser> logger)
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
                    var auctions = scope.ServiceProvider.GetRequiredService<AuctionService>();
                    var changed = await auctions.RunDueAsync();
                    if (changed > 0) _logger.LogInformation("Updated {Count} auctions", changed);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Auction check failed");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
    }
}
