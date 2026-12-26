using System;
using System.Collections.Generic;
using BannerlordSmartSuite.Core.Diagnostics;
using Xunit;

namespace BannerlordSmartSuite.Tests
{
    public sealed class SuiteDiagnosticsTests : IDisposable
    {
        public SuiteDiagnosticsTests()
        {
            SuiteDiagnostics.IsEnabledProvider = null;
            SuiteDiagnostics.Clear();
        }

        public void Dispose()
        {
            SuiteDiagnostics.IsEnabledProvider = null;
            SuiteDiagnostics.Clear();
        }

        [Fact]
        public void Record_StoresEntryAndReturnsNewestFirst()
        {
            SuiteDiagnostics.Record("SmartCaptain", "First decision", "Detail A");
            SuiteDiagnostics.Record("AutoSettlement", "Second decision", "Detail B");

            IReadOnlyList<DiagnosticEntry> recent = SuiteDiagnostics.GetRecent();

            Assert.Equal(2, recent.Count);
            Assert.Equal("AutoSettlement", recent[0].Module);
            Assert.Equal("Second decision", recent[0].Summary);
            Assert.Equal("Detail B", recent[0].Detail);
            Assert.Equal("SmartCaptain", recent[1].Module);
            Assert.Equal("First decision", recent[1].Summary);
            Assert.Equal("Detail A", recent[1].Detail);
        }

        [Fact]
        public void Record_ExceedingRingBufferCap_EvictsOldestEntriesAndKeepsLatest100()
        {
            for (int i = 1; i <= 115; i++)
            {
                SuiteDiagnostics.Record("SmartTroop", $"Entry {i}");
            }

            IReadOnlyList<DiagnosticEntry> recent = SuiteDiagnostics.GetRecent(maxCount: 200);

            Assert.Equal(100, recent.Count);
            Assert.Equal("Entry 115", recent[0].Summary);
            Assert.Equal("Entry 16", recent[99].Summary);
        }

        [Fact]
        public void GetRecent_WithModuleFilter_FiltersCaseInsensitivelyAndRespectsMaxCount()
        {
            SuiteDiagnostics.Record("SmartCaptain", "Captain 1");
            SuiteDiagnostics.Record("SmartGovernor", "Governor 1");
            SuiteDiagnostics.Record("SmartCaptain", "Captain 2");
            SuiteDiagnostics.Record("SmartCaptain", "Captain 3");

            IReadOnlyList<DiagnosticEntry> filtered = SuiteDiagnostics.GetRecent(moduleFilter: "smartcaptain", maxCount: 2);

            Assert.Equal(2, filtered.Count);
            Assert.Equal("Captain 3", filtered[0].Summary);
            Assert.Equal("Captain 2", filtered[1].Summary);
            Assert.Empty(SuiteDiagnostics.GetRecent(maxCount: 0));
        }

        [Fact]
        public void Clear_RemovesAllRecordedEntries()
        {
            SuiteDiagnostics.Record("SmartSteward", "Bought food");
            Assert.NotEmpty(SuiteDiagnostics.GetRecent());

            SuiteDiagnostics.Clear();

            Assert.Empty(SuiteDiagnostics.GetRecent());
        }

        [Fact]
        public void Record_WhenIsEnabledProviderReturnsFalse_IgnoresEntries()
        {
            SuiteDiagnostics.IsEnabledProvider = () => false;

            SuiteDiagnostics.Record("AutoDualPerks", "Granted perk");

            Assert.Empty(SuiteDiagnostics.GetRecent());
        }

        [Fact]
        public void Record_WhenIsEnabledProviderThrows_DefaultsToEnabled()
        {
            SuiteDiagnostics.IsEnabledProvider = () => throw new InvalidOperationException("Unavailable");

            SuiteDiagnostics.Record("SmartCompanion", "Equipped helmet");

            IReadOnlyList<DiagnosticEntry> recent = SuiteDiagnostics.GetRecent();
            Assert.Single(recent);
            Assert.Equal("SmartCompanion", recent[0].Module);
        }

        [Fact]
        public void Record_AssignsStrictlyIncreasingSequenceNumbers()
        {
            SuiteDiagnostics.Record("SmartSteward", "First");
            SuiteDiagnostics.Record("SmartSteward", "Second");
            SuiteDiagnostics.Record("SmartSteward", "Third");

            IReadOnlyList<DiagnosticEntry> recent = SuiteDiagnostics.GetRecent();

            Assert.Equal(3, recent.Count);
            // GetRecent returns newest-first, so sequences descend in the returned list.
            Assert.True(recent[0].Sequence > recent[1].Sequence);
            Assert.True(recent[1].Sequence > recent[2].Sequence);
        }
    }
}
