using BlazorApp.Logger.Client.Entities;
using BlazorApp.Logger.Client.Interfaces;
using System.Collections.Concurrent;
using System.Text.Json;

namespace BlazorApp.Logger.Logger
{
    public sealed class SerilogSink : ILogSink
    {
        private readonly string _path;
        private readonly ConcurrentQueue<LogEventDto> _buffer = new();
        private const int MaxItems = 2000;
        private readonly string _pattern = "*.log";
        private readonly JsonSerializerOptions _jsonOptions;

        public SerilogSink(string path, string pattern = "*.log")
        {
            _path = path;
            _pattern = pattern;

            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                IncludeFields = true
            };
        }

        // READ LOGS FROM FILES (timestamp-filtered)
        public async Task<List<string>> GetLogsSinceAsync(DateTime since)
        {
            var result = new List<string>();

            var files = Directory.GetFiles(_path, "log-*.txt");

            foreach (var file in files.OrderBy(f => f))
            {
                var fileName = Path.GetFileNameWithoutExtension(file);
                var datePart = fileName.Replace("log-", "");

                if (!DateTime.TryParseExact(datePart, "yyyyMMdd", null,
                    System.Globalization.DateTimeStyles.None, out var fileDate))
                    continue;

                if (fileDate < since.Date)
                    continue;

                // 💡 Dosyayı serbest modda aç (Serilog ile çakışmaz)
                using var fs = new FileStream(
                    file,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.ReadWrite  
                );

                using var sr = new StreamReader(fs);

                string? line;
                while ((line = await sr.ReadLineAsync()) != null)
                {
                    if (line.Length < 30)
                        continue;

                    if (!DateTimeOffset.TryParse(line[..30], out var ts))
                        continue;

                    if (ts >= since)
                        result.Add(line);
                }
            }

            return result;
        }

        public Task WriteAsync(LogEventDto evt, CancellationToken ct = default)
        {
            var logger = Serilog.Log
                .ForContext("RequestId", evt.RequestId)
                .ForContext("Module", evt.Module)
                .ForContext("ClientType", evt.ClientType)
                .ForContext("User", evt.User);

            var msg = evt.Message ?? "(no message)";
            var payload = evt.PayloadJson ?? "";

            if (!string.IsNullOrWhiteSpace(evt.Exception))
            {
                var exText = evt.Exception + (evt.StackTrace != null ? "\n" + evt.StackTrace : "");
                logger.Error(new Exception(exText), "{Message} | {Payload}", msg, payload);
                return Task.CompletedTask;
            }

            var level = evt.Level?.ToLowerInvariant();
            switch (level)
            {
                case "warn":
                case "warning":
                    logger.Warning("{Message} | {Payload}", msg, payload);
                    break;
                case "error":
                    logger.Error("{Message} | {Payload}", msg, payload);
                    break;
                case "fatal":
                    logger.Fatal("{Message} | {Payload}", msg, payload);
                    break;
                case "debug":
                    logger.Debug("{Message} | {Payload}", msg, payload);
                    break;
                default:
                    logger.Information("{Message} | {Payload}", msg, payload);
                    break;
            }

            return Task.CompletedTask;
        }

    }

}
