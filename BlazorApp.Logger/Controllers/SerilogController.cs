using BlazorApp.Logger.Client.Entities;
using BlazorApp.Logger.Components.Logger;
using BlazorApp.Logger.Logger;
using Microsoft.AspNetCore.Mvc;
using Microsoft.VisualBasic;

namespace BlazorApp.Logger.Controllers
{
    [ApiController]
    [Route("api/serilog")]
    public class SerilogController : ControllerBase
    {
        private readonly SerilogSink _sink;
        private readonly LogPipeline _pipeline;

        public SerilogController(SerilogSink sink, LogPipeline pipeline)
        {
            _sink = sink;
            _pipeline = pipeline;
        }

        [HttpGet("since")]
        public async Task<IActionResult> GetSince([FromQuery] DateTime since)
        {
            var logs = await _sink.GetLogsSinceAsync(since);
            if (logs is not null)
            {
                var result = logs
                            .Select(SerilogParser.Parse)
                            .Where(x => x != null)
                            .ToList()!;
                return Ok(result);
            }

            return Ok(new LogEventDto());
        }

        [HttpGet]
        public async Task<IActionResult> Get(
            [FromQuery] string? level = null,
            [FromQuery] string? module = null,
            [FromQuery] string? search = null)
        {
            var logs = await _sink.GetLogsSinceAsync(DateTime.Today);
            return Ok(logs);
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