namespace BlazorApp.Logger.Client.Interfaces
{
    public interface ILogEvent
    {
        string Module { get; }
        string User { get; }
        string Action { get; }
        string Level { get; }
        DateTime Timestamp { get; }
        IDictionary<string, object> Tags { get; }
        object? Payload { get; }
    }

}
