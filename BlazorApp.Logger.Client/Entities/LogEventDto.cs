namespace BlazorApp.Logger.Client.Entities
{
    public sealed record LogEventDto
    {
        public string Id { get; init; } = Guid.NewGuid().ToString();

        // Basic Log Fields
        public string RequestId { get; init; } = Guid.NewGuid().ToString();
        public string Level { get; init; } = "Info";
        public string Message { get; init; } = string.Empty;
        public string Category { get; set; } = "General";
        public string CorrelationId { get; set; } = string.Empty;
        public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;


        // client metadata
        public string ClientIp { get; set; } = string.Empty;
        public string UserAgent { get; set; } = string.Empty;
        public string Browser { get; set; } = string.Empty;
        public string Os { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string? ClientType { get; init; }


        // Optional detail fields
        public string Exception { get; set; } = string.Empty;
        public string StackTrace { get; set; } = string.Empty;
        public string User { get; set; } = string.Empty;


        // portal section (hangi modül / menü / sayfa)
        public string Module { get; init; } = string.Empty;
        public Dictionary<string, string>? Tags { get; init; }
        public string? PayloadJson { get; init; }

    }

}
