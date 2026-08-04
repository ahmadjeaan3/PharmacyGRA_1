using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PharmacyProjectGRA.Infrastructure.Options;

namespace PharmacyProjectGRA.Infrastructure.Services;

public sealed class PharmacyLicenseVerificationWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<LicenseAiServiceOptions> options,
    ILogger<PharmacyLicenseVerificationWorker> logger) : BackgroundService
{
    private readonly LicenseAiServiceOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (_options.Enabled)
                {
                    using var scope = scopeFactory.CreateScope();
                    var processor = scope.ServiceProvider.GetRequiredService<PharmacyLicenseVerificationProcessor>();
                    var processed = await processor.ProcessNextAsync(stoppingToken);
                    if (processed)
                    {
                        continue;
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "The pharmacy license verification worker encountered an error.");
            }

            await Task.Delay(TimeSpan.FromSeconds(_options.PollingIntervalSeconds), stoppingToken);
        }
    }
}
