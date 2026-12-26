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
        private static readonly List<DiagnosticEntry> Entries = new List<DiagnosticEntry>();
        private static long _nextSequence;

        public static Func<bool> IsEnabledProvider { get; set; }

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
                while (Entries.Count >= MaxEntries)
                {
                    Entries.RemoveAt(0);
                }

                Entries.Add(entry);
            }
        }

        public static IReadOnlyList<DiagnosticEntry> GetRecent(string moduleFilter = null, int maxCount = 30)
        {
            if (maxCount <= 0)
            {
                return Array.Empty<DiagnosticEntry>();
            }

            bool hasFilter = !string.IsNullOrWhiteSpace(moduleFilter);
            var result = new List<DiagnosticEntry>();

            lock (Sync)
            {
                for (int i = Entries.Count - 1; i >= 0 && result.Count < maxCount; i--)
                {
                    DiagnosticEntry entry = Entries[i];
                    if (hasFilter && !string.Equals(entry.Module, moduleFilter, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    result.Add(entry);
                }
            }

            return result;
        }

        public static void Clear()
        {
            lock (Sync)
            {
                Entries.Clear();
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
