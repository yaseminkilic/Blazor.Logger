using BlazorApp.Logger.Client.Entities;
using BlazorApp.Logger.Client.Interfaces;

namespace BlazorApp.Logger.Logger
{
    using BlazorApp.Logger.Components.Utils;
    /*
     LogPipeline hem client’lardan gelen logları hem de server içinden gelenleri Channel üzerinden kuyruğa atar; arkada bir BackgroundService tüm sink’lere yazar.
     */
    using System.Threading.Channels;

    public sealed class LogPipeline
    {
        private readonly Channel<LogEventDto> _channel;
        private readonly IReadOnlyCollection<ILogSink> _sinks;
        private readonly ILogger<LogPipeline> _logger;

        public LogPipeline(IEnumerable<ILogSink> sinks, ILogger<LogPipeline> logger)
        {
            _sinks = sinks.ToList();
            _logger = logger;

            _channel = Channel.CreateBounded<LogEventDto>(new BoundedChannelOptions(10_000)
            {
                SingleWriter = false,
                SingleReader = true,
                FullMode = BoundedChannelFullMode.DropOldest
            });
        }

        // === BU METODU KULLAN — PublishAsync YOK ===
        public ValueTask EnqueueAsync(LogEventDto evt, CancellationToken ct = default)
            => _channel.Writer.WriteAsync(evt, ct);

        public IAsyncEnumerable<LogEventDto> ReadAllAsync(CancellationToken ct = default)
            => _channel.Reader.ReadAllAsync(ct);

        public async Task FanOutAsync(LogEventDto evt, CancellationToken ct)
        {
            // Correlation
            if (string.IsNullOrWhiteSpace(evt.CorrelationId))
                evt.CorrelationId = CorrelationContext.Current ?? Guid.NewGuid().ToString();

            evt.TimestampUtc = DateTime.UtcNow;

            foreach (var sink in _sinks)
            {
                try
                {
                    await sink.WriteAsync(evt, ct);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Log sink hata verdi: {Sink}", sink.GetType().Name);
                }
            }
        }
    }

}
