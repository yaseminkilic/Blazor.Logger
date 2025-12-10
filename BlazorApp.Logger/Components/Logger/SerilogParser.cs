using BlazorApp.Logger.Client.Entities;
using System.Text.RegularExpressions;

namespace BlazorApp.Logger.Components.Logger
{
    public static class SerilogParser
    {
        private static readonly Regex LogRegex = new(
            @"^(?<ts>.+?\+\d{2}:\d{2})\s+\[(?<lvl>[A-Z]+)\]\s+(?<msg>.+?)(\s+\|\s+(?<payload>.*))?$",
            RegexOptions.Compiled
        );

        public static LogEventDto? Parse(string line)
        {
            var m = LogRegex.Match(line);
            if (!m.Success)
                return null;

            // timestamp
            var tsText = m.Groups["ts"].Value;
            if (!DateTimeOffset.TryParse(tsText, out var ts))
                return null;

            var level = m.Groups["lvl"].Value;
            var msg = m.Groups["msg"].Value;
            var payload = m.Groups["payload"].Success ? m.Groups["payload"].Value : null;

            return new LogEventDto
            {
                TimestampUtc = ts.UtcDateTime,
                Level = LevelFromSerilog(level),
                Message = msg ?? string.Empty,
                PayloadJson = payload ?? string.Empty,
                Exception = string.Empty,
                StackTrace = string.Empty,
            };
        }

        private static string LevelFromSerilog(string serilogLevel)
        {
            return serilogLevel switch
            {
                "INF" => "information",
                "WRN" => "warning",
                "ERR" => "error",
                "DBG" => "debug",
                "FTL" => "fatal",
                _ => serilogLevel.ToLowerInvariant()
            };
        }
    }
}
