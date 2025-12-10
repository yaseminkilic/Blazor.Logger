using BlazorApp.Logger.Client.Entities;
using BlazorApp.Logger.Hub;
using BlazorApp.Logger.Client.Interfaces;
using Microsoft.AspNetCore.SignalR;
using System.Collections.Concurrent;

namespace BlazorApp.Logger.Logger
{
    public sealed class InMemorySink : ILogSink
    {
        private readonly ConcurrentQueue<LogEventDto> _buffer = new();
        private readonly IHubContext<LogHub> _hubContext;
        private const int MaxItems = 2000;

        public InMemorySink(IHubContext<LogHub> hubContext)
        {
            _hubContext = hubContext;
        }

        public IReadOnlyCollection<LogEventDto> GetSnapshot()
            => _buffer.ToList();

        public Task WriteAsync(LogEventDto evt, CancellationToken ct = default)
        {
            _buffer.Enqueue(evt);
            while (_buffer.Count > MaxItems && _buffer.TryDequeue(out _)) { }

            /* Server Client’a haber verir */
            _hubContext.Clients.All.SendAsync("LogReceived", evt, cancellationToken: ct);

            return Task.CompletedTask;
        }
    }
}
