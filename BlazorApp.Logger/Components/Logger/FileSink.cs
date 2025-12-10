using BlazorApp.Logger.Client.Entities;
using BlazorApp.Logger.Client.Interfaces;
using System.Collections.Concurrent;
using System.Text.Json;

namespace BlazorApp.Logger.Logger
{
    public class FileSink : ILogSink
    {
        private readonly string _path;
        private readonly ConcurrentQueue<LogEventDto> _buffer = new();
        private const int MaxItems = 2000;
        private readonly string _pattern = "*.log";
        private readonly JsonSerializerOptions _jsonOptions;

        public FileSink(string path, string pattern = "*.log") {
            _path = path;
            _pattern = pattern;

            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                IncludeFields = true
            };
        }
        public FileSink(IWebHostEnvironment env)
        {
            _path = Path.Combine(env.ContentRootPath, "logs");
            Directory.CreateDirectory(_path);

            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                IncludeFields = true
            };
        }

        public IReadOnlyCollection<LogEventDto> GetSnapshot()
        {
            var result = new List<LogEventDto>();

            try
            {
                foreach (var file in Directory.GetFiles(_path, _pattern))
                {
                    foreach (var line in File.ReadLines(file))
                    {
                        if (string.IsNullOrWhiteSpace(line))
                            continue;

                        LogEventDto? dto = ParseLogLine(line);
                        if (dto != null)
                            result.Add(dto);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[FileSink] Error reading logs: {ex}");
            }

            // Merge with memory-buffer logs
            result.AddRange(_buffer);

            return result;
        }

        public Task WriteAsync(LogEventDto evt, CancellationToken ct = default)
        {
            _buffer.Enqueue(evt);
            while (_buffer.Count > MaxItems && _buffer.TryDequeue(out _)) { }

            var date = DateTime.UtcNow.ToString("yyyy-MM-dd");
            var file = Path.Combine(_path, $"{date}.log");

            var line = JsonSerializer.Serialize(evt) + Environment.NewLine;
            File.AppendAllTextAsync(file, line, ct);

            return Task.CompletedTask;
        }

        private LogEventDto? ParseLogLine(string line)
        {
            try
            {
                if (line.StartsWith("{") && line.EndsWith("}"))
                {
                    return JsonSerializer.Deserialize<LogEventDto>(line, _jsonOptions);
                }

                return new LogEventDto
                {
                    Id = Guid.NewGuid().ToString(),
                    TimestampUtc = DateTime.UtcNow,
                    Level = "Info",
                    Message = line,
                    Category = "File",
                    Tags = new Dictionary<string, string>()
                };
            }
            catch
            {
                return null;
            }
        }
    }
}
