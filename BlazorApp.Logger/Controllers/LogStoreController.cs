using BlazorApp.Logger.Client.Entities;
using BlazorApp.Logger.Client.Logger;
using BlazorApp.Logger.Logger;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;

namespace BlazorApp.Logger.Controllers
{
    [ApiController]
    [Route("api/logstore")]
    public class LogStoreController : ControllerBase
    {
        private readonly DatabaseSink _sink;
        private readonly LogPipeline _pipeline;

        public LogStoreController(DatabaseSink sink, LogPipeline pipeline)
        {
            _sink = sink;
            _pipeline = pipeline;
        }

        [HttpGet]
        public async Task<IActionResult> Get(
            [FromQuery] string? level = null,
            [FromQuery] string? module = null,
            [FromQuery] string? search = null)
        {
            var snapshot = (await _sink.GetSnapshot(true)).AsQueryable();

            if (!string.IsNullOrWhiteSpace(level))
                snapshot = snapshot.Where(l => l.Level == level);

            if (!string.IsNullOrWhiteSpace(module))
                snapshot = snapshot.Where(l => l.Module == module);

            if (!string.IsNullOrWhiteSpace(search))
                snapshot = snapshot.Where(l =>
                    (l.Message ?? "").Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    (l.Exception ?? "").Contains(search, StringComparison.OrdinalIgnoreCase));

            return Ok((snapshot is null ? new() : snapshot.ToList()));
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
