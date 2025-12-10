using BlazorApp.Logger.Client.Entities;
using BlazorApp.Logger.Client.Interfaces;
using BlazorApp.Logger.Components.Db;
using BlazorApp.Logger.Hub;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Radzen;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace BlazorApp.Logger.Client.Logger
{
    public class DatabaseSink : ILogSink
    {
        private readonly ConcurrentQueue<LogEventDto> _buffer = new();
        private readonly IHubContext<LogHub> _hubContext;
        private const int MaxItems = 2000;
        private readonly IDbContextFactory<LogDbContext> _contextFactory;

        public DatabaseSink(IDbContextFactory<LogDbContext> contextFactory, IHubContext<LogHub> hubContext)
        {
            _hubContext = hubContext;
            _contextFactory = contextFactory;
        }

        public async Task<IReadOnlyCollection<LogEventDto>> GetSnapshot(bool refresh)
        {
            var result = new List<LogEventDto>();
            if (refresh) {
                result = (await GetLogs());
            }

            result.AddRange(_buffer);
            return result.ToList();
        }

        public async Task<List<LogEventDto>> GetLogs()
        {
            await using var db = _contextFactory.CreateDbContext();

            var logs = await db.Logs
                .OrderByDescending(l => l.TimestampUtc)
                .Take(300)
                .ToListAsync();

            return logs.Select(l => new LogEventDto
            {
                Id = l.Id.ToString(),
                Level = l.Level,
                Message = l.Message,
                Category = l.Category,
                CorrelationId = l.CorrelationId,
                TimestampUtc = l.TimestampUtc,
                Tags = l.Tags,
                PayloadJson = l.PayloadJson
            }).ToList();
        }

        public async Task WriteAsync(LogEventDto dto, CancellationToken ct = default)
        {
            await using var db = _contextFactory.CreateDbContext();

            var entity = new LogEntity
            {
                RequestId = dto.RequestId,
                Level = dto.Level,
                Message = dto.Message,
                Category = dto.Category,
                CorrelationId = dto.CorrelationId,
                TimestampUtc = dto.TimestampUtc,
                ClientIp = dto.ClientIp,
                UserAgent = dto.UserAgent,
                Browser = dto.Browser,
                Os = dto.Os,
                Url = dto.Url,
                ClientType = dto.ClientType,
                Exception = dto.Exception,
                StackTrace = dto.StackTrace,
                User = dto.User,
                Module = dto.Module,
                Tags = dto.Tags,
                PayloadJson = dto.PayloadJson ?? string.Empty,
            };


            try
            {
                db.Logs.Add(entity);
                var rows = await db.SaveChangesAsync(ct);
                if(rows > 0)
                {
                    _buffer.Enqueue(dto);
                    while (_buffer.Count > MaxItems && _buffer.TryDequeue(out _)) { }

                    await _hubContext.Clients.All.SendAsync("LogReceived", dto, cancellationToken: ct);
                } 
            }
            catch (Exception ex)
            {
                // Eğer DB çökerse pipeline’ın tamamı çökmesin
                Console.WriteLine("[DB-SINK ERROR] " + ex.ToString());
            }
        }
    }

}


/*
 var recentLogs = await db.Logs
    .OrderByDescending(l => l.TimestampUtc)
    .Take(100)
    .ToListAsync();

var uiLogs = await db.Logs
    .Where(l => l.Category == "UI")
    .ToListAsync();

var errors = await db.Logs
    .Where(l => l.Level == "Error")
    .ToListAsync();

var since = DateTime.UtcNow.AddHours(-4);
var last4h = await db.Logs
    .Where(l => l.TimestampUtc >= since)
    .ToListAsync();

var query = "failed";
var results = await db.Logs
    .Where(l => l.Message.Contains(query))
    .ToListAsync();
 */