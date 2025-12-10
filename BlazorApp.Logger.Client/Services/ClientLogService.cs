using BlazorApp.Logger.Client.Entities;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using System.Net.Http.Json;
using System.Text.Json;

namespace BlazorApp.Logger.Client.Services
{
    public sealed class ClientLogService
    {
        private readonly HttpClient _http;
        private readonly NavigationManager _nav;
        private readonly IJSRuntime _js;
        private readonly string _moduleName;

        public ClientLogService(
            IHttpClientFactory factory, 
            NavigationManager nav,
            IJSRuntime js, 
            string moduleName = "WasmClient")
        {
            _http = factory.CreateClient("server-api");
            _nav = nav;
            _js = js;
            _moduleName = moduleName;
            _http.BaseAddress = new Uri(_nav.BaseUri);
        }

        public Task InfoAsync(string message, object? payload = null,
            string category = "UI",
            string module = null)
            => LogAsync(message, payload, "Info", category, module);

        public Task ErrorAsync(string message, 
            Exception ex, 
            object? payload = null, 
            string category = "UI",
            string module = null)
            => LogAsync(message, payload, "Error", category, module, ex);

        public async Task LogAsync(
            string message,
            object? payload = default,
            string level = "Info",
            string category = "UI",
            string module = null,
            Exception? exception = null)
        {
            var ua = await _js.InvokeAsync<string>("logging.getUserAgent");
            var screen = await _js.InvokeAsync<ScreenInfo>("logging.getScreenInfo");

            var dto = new LogEventDto
            {
                RequestId = Guid.NewGuid().ToString(),
                Message = message,
                Level = level,
                Category = category,
                CorrelationId = Guid.NewGuid().ToString(),
                TimestampUtc = DateTime.UtcNow,
                ClientIp = string.Empty,
                UserAgent = ua,
                Browser = "-",
                Os = "-",
                Url = _nav.Uri,
                ClientType = "Wasm",
                Exception = exception?.Message ?? "-",
                StackTrace = exception?.StackTrace ?? "-",
                User ="Wasm Client",
                Module = module ?? _moduleName,
                Tags = new Dictionary<string, string>() {
                    ["Tag1"] = "Value1",
                    ["Tag2"] = "Value2"
                },
                PayloadJson = payload is null ? null : JsonSerializer.Serialize(payload),
            };

            try
            {
                var request = new HttpRequestMessage(HttpMethod.Post, "/api/loginmemory");
                request.Headers.Add("X-Client", "BlazorWasm");
                request.Content = JsonContent.Create(dto);
                await _http.SendAsync(request);

                request = new HttpRequestMessage(HttpMethod.Post, "/api/logstore");
                request.Headers.Add("X-Client", "BlazorWasm");
                request.Content = JsonContent.Create(dto);
                await _http.SendAsync(request);


                request = new HttpRequestMessage(HttpMethod.Post, "/api/logfile");
                request.Headers.Add("X-Client", "BlazorWasm");
                request.Content = JsonContent.Create(dto);
                await _http.SendAsync(request);



                request = new HttpRequestMessage(HttpMethod.Post, "/api/serilog");
                request.Headers.Add("X-Client", "BlazorWasm");
                request.Content = JsonContent.Create(dto);
                await _http.SendAsync(request);

                //await _http.PostAsJsonAsync("/api/loginmemory", dto);
                //await _http.PostAsJsonAsync("/api/logstore", dto);
                //await _http.PostAsJsonAsync("/api/logfile", dto);
            }
            catch { }
        }
        private record ScreenInfo(int width, int height);
    }

}
