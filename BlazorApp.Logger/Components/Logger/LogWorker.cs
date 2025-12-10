
namespace BlazorApp.Logger.Logger
{
    public sealed class LogWorker : BackgroundService
    {
        private readonly LogPipeline _pipeline;

        public LogWorker(LogPipeline pipeline) => _pipeline = pipeline;

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await foreach (var evt in _pipeline.ReadAllAsync(stoppingToken))
            {
                await _pipeline.FanOutAsync(evt, stoppingToken);
            }
        }
    }

}
