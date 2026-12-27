using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Channels;

namespace Hydra.Infrastructure.Logs
{
    /// <summary>
    /// Captures all stdout/stderr console output (Serilog console sink + direct Console.WriteLine)
    /// into an in-memory ring buffer and non-blocking channel for live SignalR streaming.
    /// </summary>
    public static class ConsoleLogStore
    {
        public const int MaxBufferSize = 2000;

        private static readonly object _bufferLock = new();
        private static readonly LinkedList<ConsoleLogEntry> _buffer = new();
        private static readonly Channel<ConsoleLogEntry> _channel = Channel.CreateBounded<ConsoleLogEntry>(
            new BoundedChannelOptions(MaxBufferSize)
            {
                FullMode = BoundedChannelFullMode.DropOldest,
                SingleReader = true,
                SingleWriter = false
            });

        private static readonly AsyncLocal<bool> _suppressCapture = new();
        private static readonly Regex _ansiRegex = new(@"\x1B\[[0-?]*[ -/]*[@-~]", RegexOptions.Compiled);
        private static readonly Regex _serilogPrefixRegex = new(
            @"^\[(?<time>\d{2}:\d{2}:\d{2})\s+(?<lvl>VRB|DBG|INF|WRN|ERR|FTL)\]\s?(?<msg>.*)$",
            RegexOptions.Compiled | RegexOptions.Singleline);

        private static long _nextId;
        private static int _installed;
        private static string _lastLevel = "Information";
        private static DateTime _lastEntryUtc = DateTime.MinValue;

        public static bool SuppressCapture
        {
            get => _suppressCapture.Value;
            set => _suppressCapture.Value = value;
        }

        public static ChannelReader<ConsoleLogEntry> Reader => _channel.Reader;

        public static void InstallConsoleInterceptor()
        {
            if (Interlocked.CompareExchange(ref _installed, 1, 0) != 0)
            {
                return;
            }

            var originalOut = Console.Out;
            var originalError = Console.Error;

            Console.SetOut(new ConsoleInterceptingTextWriter(originalOut, "stdout"));
            Console.SetError(new ConsoleInterceptingTextWriter(originalError, "stderr"));
        }

        internal static void RecordRawLine(string rawText, string stream)
        {
            if (SuppressCapture || string.IsNullOrEmpty(rawText))
            {
                return;
            }

            var cleaned = _ansiRegex.Replace(rawText, string.Empty).Replace("\r\n", "\n").TrimEnd('\r', '\n');
            if (string.IsNullOrWhiteSpace(cleaned) ||
                cleaned.Contains("/Setting/GetConsoleLogs", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var now = DateTime.UtcNow;
            var (level, message) = ParseLevelAndMessage(cleaned, stream, now);

            var entry = new ConsoleLogEntry
            {
                Id = Interlocked.Increment(ref _nextId),
                TimestampUtc = now,
                Level = level,
                Message = message,
                RawLine = cleaned,
                Stream = stream
            };

            lock (_bufferLock)
            {
                _buffer.AddLast(entry);
                while (_buffer.Count > MaxBufferSize)
                {
                    _buffer.RemoveFirst();
                }
            }

            _channel.Writer.TryWrite(entry);
        }

        public static List<ConsoleLogEntry> GetSnapshot(long afterId = 0, string? search = null, int limit = 500)
        {
            var effectiveLimit = Math.Clamp(limit, 1, MaxBufferSize);
            var hasSearch = !string.IsNullOrWhiteSpace(search);
            var term = hasSearch ? search!.Trim() : string.Empty;

            List<ConsoleLogEntry> items;
            lock (_bufferLock)
            {
                IEnumerable<ConsoleLogEntry> query = _buffer;

                if (afterId > 0)
                {
                    query = query.Where(x => x.Id > afterId);
                }

                if (hasSearch)
                {
                    query = query.Where(x =>
                        x.RawLine.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                        x.Level.Contains(term, StringComparison.OrdinalIgnoreCase));
                }

                items = query.ToList();
            }

            if (items.Count > effectiveLimit)
            {
                items = items.Skip(items.Count - effectiveLimit).ToList();
            }

            return items;
        }

        public static void Clear()
        {
            lock (_bufferLock)
            {
                _buffer.Clear();
            }
        }

        private static (string Level, string Message) ParseLevelAndMessage(string cleaned, string stream, DateTime now)
        {
            var match = _serilogPrefixRegex.Match(cleaned);
            if (match.Success)
            {
                var lvlCode = match.Groups["lvl"].Value;
                var msg = match.Groups["msg"].Value;
                var mapped = lvlCode switch
                {
                    "VRB" => "Verbose",
                    "DBG" => "Debug",
                    "INF" => "Information",
                    "WRN" => "Warning",
                    "ERR" => "Error",
                    "FTL" => "Fatal",
                    _ => "Information"
                };

                _lastLevel = mapped;
                _lastEntryUtc = now;
                return (mapped, msg);
            }

            if (stream == "stderr" ||
                cleaned.StartsWith("[THROW EXCEPTION]", StringComparison.OrdinalIgnoreCase) ||
                cleaned.StartsWith("Unhandled exception", StringComparison.OrdinalIgnoreCase) ||
                cleaned.StartsWith("fail:", StringComparison.OrdinalIgnoreCase))
            {
                _lastLevel = "Error";
                _lastEntryUtc = now;
                return ("Error", cleaned);
            }

            if (cleaned.StartsWith("warn:", StringComparison.OrdinalIgnoreCase))
            {
                _lastLevel = "Warning";
                _lastEntryUtc = now;
                return ("Warning", cleaned);
            }

            if ((now - _lastEntryUtc).TotalMilliseconds < 250 &&
                (_lastLevel == "Error" || _lastLevel == "Fatal" || _lastLevel == "Warning") &&
                IsStackOrExceptionContinuation(cleaned))
            {
                _lastEntryUtc = now;
                return (_lastLevel, cleaned);
            }

            _lastLevel = "Information";
            _lastEntryUtc = now;
            return ("Information", cleaned);
        }

        private static bool IsStackOrExceptionContinuation(string line)
        {
            return line.StartsWith("   at ", StringComparison.Ordinal) ||
                   line.StartsWith("\tat ", StringComparison.Ordinal) ||
                   line.StartsWith("--- End of stack trace", StringComparison.Ordinal) ||
                   line.StartsWith(" --->", StringComparison.Ordinal) ||
                   line.Contains("Exception:", StringComparison.Ordinal);
        }

        private sealed class ConsoleInterceptingTextWriter : TextWriter
        {
            private readonly TextWriter _inner;
            private readonly string _streamName;
            private readonly object _lock = new();
            private readonly StringBuilder _lineBuffer = new();

            public ConsoleInterceptingTextWriter(TextWriter inner, string streamName)
            {
                _inner = inner;
                _streamName = streamName;
            }

            public override Encoding Encoding => _inner.Encoding;

            public override void Write(char value)
            {
                _inner.Write(value);
                if (SuppressCapture) return;

                lock (_lock)
                {
                    if (value == '\n')
                    {
                        FlushBufferUnsafe();
                    }
                    else if (value != '\r')
                    {
                        _lineBuffer.Append(value);
                    }
                }
            }

            public override void Write(char[] buffer, int index, int count)
            {
                _inner.Write(buffer, index, count);
                if (SuppressCapture || count <= 0) return;

                AppendSpan(new ReadOnlySpan<char>(buffer, index, count));
            }

            public override void Write(string? value)
            {
                _inner.Write(value);
                if (SuppressCapture || string.IsNullOrEmpty(value)) return;

                AppendSpan(value.AsSpan());
            }

            public override void WriteLine()
            {
                _inner.WriteLine();
                if (SuppressCapture) return;

                lock (_lock)
                {
                    FlushBufferUnsafe();
                }
            }

            public override void WriteLine(string? value)
            {
                _inner.WriteLine(value);
                if (SuppressCapture) return;

                lock (_lock)
                {
                    if (_lineBuffer.Length == 0 && !string.IsNullOrEmpty(value) && value.Contains('\n'))
                    {
                        RecordRawLine(value, _streamName);
                        return;
                    }

                    if (!string.IsNullOrEmpty(value))
                    {
                        AppendSpanUnsafe(value.AsSpan());
                    }

                    FlushBufferUnsafe();
                }
            }

            public override void Flush()
            {
                _inner.Flush();
            }

            public override Task FlushAsync()
            {
                return _inner.FlushAsync();
            }

            private void AppendSpan(ReadOnlySpan<char> chars)
            {
                lock (_lock)
                {
                    AppendSpanUnsafe(chars);
                }
            }

            private void AppendSpanUnsafe(ReadOnlySpan<char> chars)
            {
                for (var i = 0; i < chars.Length; i++)
                {
                    var ch = chars[i];
                    if (ch == '\n')
                    {
                        FlushBufferUnsafe();
                    }
                    else if (ch != '\r')
                    {
                        _lineBuffer.Append(ch);
                    }
                }
            }

            private void FlushBufferUnsafe()
            {
                if (_lineBuffer.Length == 0)
                {
                    return;
                }

                var line = _lineBuffer.ToString();
                _lineBuffer.Clear();
                RecordRawLine(line, _streamName);
            }
        }
    }
}
