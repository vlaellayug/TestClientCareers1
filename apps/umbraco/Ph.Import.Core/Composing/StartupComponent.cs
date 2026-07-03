using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Extensions;
using Umbraco.Cms.Core.Composing;

namespace Ph.Import.Core.Composing
{
    /// <summary>
    /// Startup component that checks for missing lookups and, if needed,
    /// kicks off provider-specific generation via ILookupStartupRunner.
    /// </summary>
    public sealed class StartupComponent : IComponent
    {
        private readonly IServiceScopeFactory scopeFactory;
        private readonly IOptions<ImportConfig> importConfig;
        private readonly IWebHostEnvironment env;
        private readonly ILogger<StartupComponent> logger;

        private CancellationTokenSource? _cts;
        private Task? _backgroundTask;

        public StartupComponent(IServiceScopeFactory scopeFactory, IOptions<ImportConfig> importConfig, IWebHostEnvironment env, ILogger<StartupComponent> logger)
        {
            this.scopeFactory = scopeFactory;
            this.importConfig = importConfig;
            this.env = env;
            this.logger = logger;
        }

        public void Initialize()
        {
            try
            {
                var lookupDir = env.MapPathPhDataRoot(importConfig.Value.LookUpDirectory);
                var hasFiles = Directory.Exists(lookupDir) && Directory.EnumerateFiles(lookupDir).Any();
                if (hasFiles) return;

                logger.LogInformation("No search lookups found in {LookupDir} at startup. Will generate them...", importConfig.Value.LookUpDirectory);

                // Reset previous token/task (if any)
                _cts?.Cancel();
                _cts?.Dispose();
                _cts = new CancellationTokenSource();
                var token = _cts.Token;

                _backgroundTask = Task.Run(async () =>
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    var runner = scope.ServiceProvider.GetRequiredService<ILookupStartupRunner>();
                    await runner.RunAsync(token);
                });

                _backgroundTask.ContinueWith(t =>
                {
                    if (t.IsFaulted)
                        logger.LogError(t.Exception, "Lookup generation failed with an unhandled exception.");
                    else if (t.IsCanceled)
                        logger.LogInformation("Lookup generation was cancelled.");
                    else
                        logger.LogInformation("Lookup generation completed successfully.");
                }, TaskContinuationOptions.ExecuteSynchronously);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error while checking lookup directory existence at startup. Lookup generation may not have started.");
            }
        }

        public void Terminate()
        {
            _cts?.Cancel();

            if (_backgroundTask is not null)
            {
                try
                {
                    // Give it a moment to observe cancellation and finish cleanly
                    if (!_backgroundTask.Wait(TimeSpan.FromSeconds(5)))
                    {
                        logger.LogWarning("Lookup generation task did not complete within shutdown timeout.");
                    }
                }
                catch (AggregateException ae)
                {
                    foreach (var ex in ae.Flatten().InnerExceptions)
                    {
                        if (ex is not OperationCanceledException)
                            logger.LogError(ex, "Exception while waiting for lookup generation task to terminate.");
                    }
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Unexpected exception while waiting for lookup generation task to terminate.");
                }
            }

            _cts?.Dispose();
            _cts = null;
            _backgroundTask = null;
        }
    }
}
