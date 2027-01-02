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

        [Fact]
        public void FormatReport_SameTimestampEntriesReturnedNewestFirst_PreservesRecordingOrderViaSequence()
        {
            DateTime sameTime = new DateTime(2026, 1, 1, 14, 30, 5);
            var newestFirst = new[]
            {
                new DiagnosticEntry(sameTime, "SmartSteward", "Bought horses", string.Empty, sequence: 3),
                new DiagnosticEntry(sameTime, "SmartSteward", "Bought food", string.Empty, sequence: 2),
                new DiagnosticEntry(sameTime, "SmartSteward", "Sold loot", string.Empty, sequence: 1)
            };

            string report = DiagnosticsFormatter.FormatReport(newestFirst, turkish: false);

            int soldIdx = report.IndexOf("Sold loot", StringComparison.Ordinal);
            int foodIdx = report.IndexOf("Bought food", StringComparison.Ordinal);
            int horsesIdx = report.IndexOf("Bought horses", StringComparison.Ordinal);
            Assert.True(soldIdx >= 0 && foodIdx > soldIdx && horsesIdx > foodIdx);
        }

        [Fact]
        public void FormatReport_BackwardClockJump_PreservesRecordingOrderViaSequence()
        {
            var entries = new[]
            {
                new DiagnosticEntry(new DateTime(2026, 1, 1, 14, 0, 0), "SmartSteward", "Second entry", string.Empty, sequence: 2),
                new DiagnosticEntry(new DateTime(2026, 1, 1, 15, 0, 0), "SmartSteward", "First entry", string.Empty, sequence: 1)
            };

            string report = DiagnosticsFormatter.FormatReport(entries, turkish: false);

            int firstIdx = report.IndexOf("First entry", StringComparison.Ordinal);
            int secondIdx = report.IndexOf("Second entry", StringComparison.Ordinal);
            Assert.True(firstIdx >= 0 && secondIdx > firstIdx);
        }

        [Fact]
        public void FormatReport_MultiLineDetail_IndentsAllLines()
        {
            var entries = new[]
            {
                new DiagnosticEntry(new DateTime(2026, 1, 1, 14, 30, 0), "SmartCaptain", "Assigned", "Line 1\nLine 2\r\nLine 3", sequence: 1)
            };

            string report = DiagnosticsFormatter.FormatReport(entries, turkish: false);

            Assert.Contains("  Line 1", report);
            Assert.Contains("  Line 2", report);
            Assert.Contains("  Line 3", report);
        }
    }
}
