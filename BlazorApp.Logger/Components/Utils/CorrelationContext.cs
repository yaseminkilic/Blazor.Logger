namespace BlazorApp.Logger.Components.Utils
{
    public class CorrelationContext
    {
        private static readonly AsyncLocal<string?> _current = new();

        public static string? Current
        {
            get => _current.Value;
            set => _current.Value = value;
        }
    }
}
