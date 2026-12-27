namespace Hydra.Infrastructure.Logs
{
    public sealed class ConsoleLogEntry
    {
        public long Id { get; init; }
        public DateTime TimestampUtc { get; init; }
        public string Level { get; init; } = "Information";
        public string Message { get; init; } = string.Empty;
        public string RawLine { get; init; } = string.Empty;
        public string Stream { get; init; } = "stdout";
    }
}
