namespace BlazorApp.Logger.Client.Entities
{
    public class LogEntity
    {
        public int Id { get; set; }

        // Basic Log Fields
        public string RequestId { get; set; } = string.Empty;
        public string Level { get; set; } = "Info"; // Info,Warn,Error,Debug,Critical
        public string Message { get; set; } = string.Empty; // Main log message
        public string Category { get; set; } = "General"; // UI,API,Auth,DB, Network
        public string CorrelationId { get; set; } = string.Empty; // Trace request chain
        public DateTime TimestampUtc { get; set; } = DateTime.UtcNow; // Always UTC


        // Client Metadata
        public string? ClientIp { get; set; } = string.Empty;
        public string? UserAgent { get; set; } = string.Empty;
        public string? Browser { get; set; } = string.Empty; // Parsed from UserAgent
        public string? Os { get; set; } = string.Empty; // Parsed OS info
        public string? Url { get; set; } = string.Empty; // Page URL
        public string? ClientType { get; set; } = string.Empty;


        // Optional detail fields
        public string? Exception { get; set; } = string.Empty; // Exception message
        public string? StackTrace { get; set; } = string.Empty; // Stack trace
        public string? User { get; set; } = string.Empty; // Optional user identity


        // portal section (hangi modül / menü / sayfa)
        public string Module { get; set; } = string.Empty; // Which portal module
        public Dictionary<string, string>? Tags { get; init; }
        public string? PayloadJson { get; set; } = string.Empty; // extra JSON to store
    }
}
