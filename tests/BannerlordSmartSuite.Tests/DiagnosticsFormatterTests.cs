using System;
using BannerlordSmartSuite.Core.Diagnostics;
using BannerlordSmartSuite.Diagnostics;
using Xunit;

namespace BannerlordSmartSuite.Tests
{
    public class DiagnosticsFormatterTests
    {
        [Fact]
        public void FormatReport_EmptyOrNullEntries_ReturnsLocalizedEmptyMessage()
        {
            string enNull = DiagnosticsFormatter.FormatReport(null, turkish: false);
            string enEmpty = DiagnosticsFormatter.FormatReport(Array.Empty<DiagnosticEntry>(), turkish: false);
            string trEmpty = DiagnosticsFormatter.FormatReport(Array.Empty<DiagnosticEntry>(), turkish: true);

            Assert.Contains("No diagnostic entries", enNull);
            Assert.Equal(enNull, enEmpty);
            Assert.Contains("tanı kaydı bulunmuyor", trEmpty);
        }

        [Fact]
        public void FormatReport_WithEntries_FormatsChronologicallyInEnglishAndTurkish()
        {
            var entries = new[]
            {
                new DiagnosticEntry(new DateTime(2026, 1, 1, 14, 30, 5), "SmartSteward", "Bought 12 food", "Variety added: 3"),
                new DiagnosticEntry(new DateTime(2026, 1, 1, 14, 15, 0), "", "Started session", string.Empty)
            };

            string en = DiagnosticsFormatter.FormatReport(entries, turkish: false);
            string tr = DiagnosticsFormatter.FormatReport(entries, turkish: true);

            Assert.StartsWith("Recent 2 diagnostic entries:", en);
            Assert.Contains("[14:15:00] [General] Started session", en);
            Assert.Contains("[14:30:05] [SmartSteward] Bought 12 food", en);
            Assert.Contains("  Variety added: 3", en);
            Assert.True(en.IndexOf("14:15:00", StringComparison.Ordinal) < en.IndexOf("14:30:05", StringComparison.Ordinal));

            Assert.StartsWith("Son 2 karar kaydı:", tr);
            Assert.Contains("[14:15:00] [Genel] Started session", tr);
            Assert.Contains("[14:30:05] [SmartSteward] Bought 12 food", tr);
        }
    }
}
