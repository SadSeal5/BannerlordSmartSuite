using System;
using System.Collections.Generic;

namespace BannerlordSmartSuite.Core.Diagnostics
{
    public readonly struct DiagnosticEntry
    {
        public DiagnosticEntry(DateTime timestamp, string module, string summary, string detail)
            : this(timestamp, module, summary, detail, 0)
        {
        }

        public DiagnosticEntry(DateTime timestamp, string module, string summary, string detail, long sequence)
        {
            Timestamp = timestamp;
            Module = module ?? string.Empty;
            Summary = summary ?? string.Empty;
            Detail = detail ?? string.Empty;
            Sequence = sequence;
        }

        public DateTime Timestamp { get; }
        public string Module { get; }
        public string Summary { get; }
        public string Detail { get; }
        public long Sequence { get; }
    }

    public static class SuiteDiagnostics
    {
        private const int MaxEntries = 100;
        private static readonly object Sync = new object();
        private static readonly DiagnosticEntry[] RingBuffer = new DiagnosticEntry[MaxEntries];
        private static int _head;
        private static int _count;
        private static long _nextSequence;
        private static volatile Func<bool> _isEnabledProvider;

        public static Func<bool> IsEnabledProvider
        {
            get => _isEnabledProvider;
            set => _isEnabledProvider = value;
        }

        public static void Record(string module, string summary, string detail = "")
        {
            if (!IsDiagnosticsEnabled())
            {
                return;
            }

            lock (Sync)
            {
                long seq = ++_nextSequence;
                var entry = new DiagnosticEntry(DateTime.Now, module, summary, detail, seq);
                RingBuffer[_head] = entry;
                _head = (_head + 1) % MaxEntries;
                if (_count < MaxEntries)
                {
                    _count++;
                }
            }
        }

        public static IReadOnlyList<DiagnosticEntry> GetRecent(string moduleFilter = null, int maxCount = 30)
        {
            if (maxCount <= 0)
            {
                return Array.Empty<DiagnosticEntry>();
            }

            bool hasFilter = !string.IsNullOrWhiteSpace(moduleFilter);

            lock (Sync)
            {
                if (_count == 0)
                {
                    return Array.Empty<DiagnosticEntry>();
                }

                var result = new List<DiagnosticEntry>(Math.Min(maxCount, _count));
                for (int offset = 1; offset <= _count && result.Count < maxCount; offset++)
                {
                    int idx = (_head - offset + MaxEntries) % MaxEntries;
                    DiagnosticEntry entry = RingBuffer[idx];
                    if (hasFilter && !string.Equals(entry.Module, moduleFilter, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    result.Add(entry);
                }

                return result;
            }
        }

        public static void Clear()
        {
            lock (Sync)
            {
                Array.Clear(RingBuffer, 0, RingBuffer.Length);
                _head = 0;
                _count = 0;
            }
        }

        private static bool IsDiagnosticsEnabled()
        {
            Func<bool> provider = IsEnabledProvider;
            if (provider == null)
            {
                return true;
            }

            try
            {
                return provider();
            }
            catch
            {
                return true;
            }
        }
    }
}
