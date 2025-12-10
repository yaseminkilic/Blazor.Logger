using BlazorApp.Logger.Client.Entities;

namespace BlazorApp.Logger.Client.Interfaces
{
    public interface ILogSink
    {
        Task WriteAsync(LogEventDto evt, CancellationToken ct = default);
    }
}
