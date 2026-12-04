using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Rozetka.Infrastructure.Persistence
{
    /// <summary>
    /// Runs <see cref="DbInitializer"/> when the host starts. It is a hosted service so that
    /// EF Core design-time tools (which stop before the host starts) never touch the database.
    /// </summary>
    internal sealed class DbInitializerHostedService : IHostedService
    {
        private readonly IServiceProvider _services;
        private readonly ILogger<DbInitializerHostedService> _logger;

        public DbInitializerHostedService(IServiceProvider services, ILogger<DbInitializerHostedService> logger)
        {
            _services = services;
            _logger = logger;
        }

        public Task StartAsync(CancellationToken cancellationToken) =>
            DbInitializer.InitializeAsync(_services, _logger, cancellationToken);

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
