using BlazorApp.Logger.Client.Entities;
using BlazorApp.Logger.Logger;
using Microsoft.AspNetCore.Mvc;

namespace BlazorApp.Logger.Controllers
{
    [ApiController]
    [Route("api/loginmemory")]
    public class LogInMemoryController : ControllerBase
    {
        private readonly InMemorySink _sink;
        private readonly LogPipeline _pipeline;

        public LogInMemoryController(InMemorySink sink, LogPipeline pipeline)
        {
            _sink = sink;
            _pipeline = pipeline;
        }

        [HttpGet("raw-since")]
        public IActionResult GetLogsSince([FromQuery] DateTime since)
        {
            var todayFile = Path.Combine("logs", $"log-{since:yyyyMMdd}.txt");

            if (!System.IO.File.Exists(todayFile))
                return NotFound("No log file for that date");

            var lines = System.IO.File.ReadAllLines(todayFile);
            var result = new List<string>();

            foreach (var line in lines)
            {
                // 1) Timestamp'i ilk 30 karakterden parse et
                // örneğin: "2025-01-10 12:33:10.123 +03:00"
                if (line.Length < 30)
                    continue;

                if (!DateTimeOffset.TryParse(line[..30], out var ts))
                    continue;

                // 2) Tarih filtresi
                if (ts.UtcDateTime >= since.ToUniversalTime())
                    result.Add(line);
            }

            return Ok(result);
        }

        [HttpGet]
        public IActionResult Get(
            [FromQuery] string? level = null,
            [FromQuery] string? module = null,
            [FromQuery] string? search = null)
        {
            var snapshot = _sink.GetSnapshot().AsQueryable();

            if (!string.IsNullOrWhiteSpace(level))
                snapshot = snapshot.Where(l => l.Level == level);

            if (!string.IsNullOrWhiteSpace(module))
                snapshot = snapshot.Where(l => l.Module == module);

            if (!string.IsNullOrWhiteSpace(search))
                snapshot = snapshot.Where(l =>
                    (l.Message ?? "").Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    (l.Exception ?? "").Contains(search, StringComparison.OrdinalIgnoreCase));

            return Ok((snapshot is null ? new(): snapshot.ToList()));
        }

        [HttpPost]
        public async Task<IActionResult> Post([FromBody] LogEventDto dto, CancellationToken ct = default)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    await _pipeline.FanOutAsync(dto, ct);
                    return Ok();
                }
            }
            catch (Exception ex)
            {
                await _pipeline.EnqueueAsync(dto);
                return BadRequest(ModelState);
            }

            Console.WriteLine("MODEL STATE ERROR:");
            foreach (var e in ModelState)
                Console.WriteLine($"{e.Key}: {string.Join(", ", e.Value.Errors.Select(er => er.ErrorMessage))}");

            return BadRequest(ModelState);
        }
       
    }
}