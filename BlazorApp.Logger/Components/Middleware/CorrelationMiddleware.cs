using BlazorApp.Logger.Client.Entities;
using BlazorApp.Logger.Components.Utils;
using BlazorApp.Logger.Logger;
using System.Text.Json;

public sealed class CorrelationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly LogPipeline _pipeline;

    public CorrelationMiddleware(RequestDelegate next, LogPipeline pipeline)
    {
        _next = next;
        _pipeline = pipeline;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        string correlationId, requestId = Guid.NewGuid().ToString();

        if (context.Request.Headers.TryGetValue("X-Correlation-ID", out var incoming) &&
            !string.IsNullOrWhiteSpace(incoming))
        {
            correlationId = incoming!;
        }
        else
        {
            if (context.TraceIdentifier is not null)
                requestId = context.TraceIdentifier;

            correlationId = requestId;
            context.Response.Headers["X-Correlation-ID"] = correlationId;
        }

        CorrelationContext.Current = correlationId;

        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            var evt = new LogEventDto
            {
                RequestId = requestId,
                Module = "Middleware",
                User = context.User?.Identity?.Name ?? "anon",
                Level = "Error",
                Message = "Unhandled exception",
                Exception = ex.Message,
                StackTrace = ex.ToString(),
                ClientIp = context.Connection.RemoteIpAddress?.ToString(),
                UserAgent = context.Request.Headers["User-Agent"].ToString(),
                ClientType = "Server",
                TimestampUtc = DateTime.UtcNow,
                CorrelationId = correlationId
            };

            await _pipeline.FanOutAsync(evt, CancellationToken.None);
            /*
            await _pipeline.EnqueueAsync(evt);
            // If response already started → propagate error
            if (context.Response.HasStarted) throw;
            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/json";
            var problem = new
            {
                title = "An error occurred",
                requestId
            };
            await context.Response.WriteAsync(JsonSerializer.Serialize(problem));
            */
        }
    }
}