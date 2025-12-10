using BlazorApp.Logger.Client.Entities;
using BlazorApp.Logger.Components.Utils;
using BlazorApp.Logger.Logger;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;
using System.Text.Json;

namespace BlazorApp.Logger.Services
{
    public class LogService
    {
        private readonly LogPipeline _pipeline;
        private readonly AuthenticationStateProvider _auth;
        private readonly NavigationManager _nav;
        private readonly IJSRuntime JS;

        public LogService(LogPipeline pipeline, AuthenticationStateProvider auth, NavigationManager nav)
        {
            _pipeline = pipeline;
            _auth = auth;
            _nav = nav;
        }

        // ---- INFO ----
        public async Task InfoAsync(string module, string message, object? payload = null)
        {
            var evt = await CreateEventAsync(message, payload, "Info", module);
            await _pipeline.EnqueueAsync(evt);
        }

        // ---- WARNING ----
        public async Task WarnAsync(string module, string message, object? payload = null)
        {
            var evt = await CreateEventAsync(message, payload, "Warn", module);
            await _pipeline.EnqueueAsync(evt);
        }

        // ---- ERROR ----
        public async Task ErrorAsync(string module, string message, Exception ex, object? payload = null)
        {
            var evt = await CreateEventAsync(message, payload, "Error", module);
            evt = evt with
            {
                Exception = ex.Message,
                StackTrace = ex.ToString()
            };

            await _pipeline.EnqueueAsync(evt);
        }

        // ==============================
        // INTERNAL HELPER
        // ==============================
        private async Task<LogEventDto> CreateEventAsync(
            string message,
            object? payload,
            string level = "Info",
            string module = "Portal")
        {
            var user = await GetUserNameAsync();

            return new LogEventDto
            {
                Module = module,
                User = user,
                Message = message,
                Level = level,
                Url = _nav.Uri,
                UserAgent = await JS.InvokeAsync<string>("navigator.userAgent"),
                TimestampUtc = DateTime.UtcNow,
                CorrelationId = CorrelationContext.Current ?? Guid.NewGuid().ToString(),
                PayloadJson = payload is null ? null : JsonSerializer.Serialize(payload),
                ClientType = "Server"
            };
        }

        private async Task<string> GetUserNameAsync()
        {
            try
            {
                var state = await _auth.GetAuthenticationStateAsync();
                var user = state.User;

                if (user?.Identity?.IsAuthenticated == true)
                    return user.Identity.Name ?? "unknown";

                return "anonymous";
            }
            catch
            {
                return "unknown";
            }
        }
    }

}
