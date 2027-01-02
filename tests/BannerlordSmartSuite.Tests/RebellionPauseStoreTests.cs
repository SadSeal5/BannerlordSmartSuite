using System.Collections.Generic;
using BannerlordSmartSuite.AutoSettlement;
using Xunit;

namespace BannerlordSmartSuite.Tests
{
    public class RebellionPauseStoreTests
    {
        [Theory]
        [InlineData(true, 20f, false, RebellionPauseAction.Pause)]
        [InlineData(true, 20f, true, RebellionPauseAction.Pause)]
        [InlineData(true, 30f, true, RebellionPauseAction.Hold)]
        [InlineData(true, 35f, true, RebellionPauseAction.Hold)]
        [InlineData(true, 30f, false, RebellionPauseAction.Normal)] // never paused: keep auto-building in the 25-35 band
        [InlineData(true, 25f, false, RebellionPauseAction.Normal)]
        [InlineData(true, 36f, true, RebellionPauseAction.Resume)]
        [InlineData(true, 60f, false, RebellionPauseAction.Normal)]
        [InlineData(false, 10f, true, RebellionPauseAction.Resume)]
        [InlineData(false, 10f, false, RebellionPauseAction.Normal)]
        [InlineData(true, float.NaN, true, RebellionPauseAction.Hold)]
        [InlineData(true, float.NaN, false, RebellionPauseAction.Normal)]
        public void Decide_PausesBelowThresholdAndResumesOnlyAfterRecovery(bool enabled, float loyalty, bool hasPaused, RebellionPauseAction expected)
        {
            Assert.Equal(expected, RebellionPausePolicy.Decide(enabled, loyalty, hasPaused));
        }

        [Theory]
        [InlineData(40f, 10f, 50f)]  // defaults: festivals run until 50, so the queue stays paused until then
        [InlineData(20f, 5f, 35f)]   // never resume below the 35 floor
        [InlineData(40f, -5f, 40f)]  // negative hysteresis is ignored
        [InlineData(100f, 25f, 90f)] // capped: loyalty never exceeds 100, so an uncapped threshold would never resume
        [InlineData(80f, 10f, 90f)]
        public void ResolveResumeThreshold_MatchesDailyProjectFestivalExit(float critical, float hysteresis, float expected)
        {
            Assert.Equal(expected, RebellionPausePolicy.ResolveResumeThreshold(critical, hysteresis));
        }

        [Theory]
        [InlineData(45f, true, RebellionPauseAction.Hold)]    // still within festival hysteresis
        [InlineData(50f, true, RebellionPauseAction.Hold)]
        [InlineData(51f, true, RebellionPauseAction.Resume)]
        [InlineData(45f, false, RebellionPauseAction.Normal)] // never paused: keep auto-building
        public void Decide_UsesConfiguredResumeThreshold(float loyalty, bool hasPaused, RebellionPauseAction expected)
        {
            Assert.Equal(expected, RebellionPausePolicy.Decide(true, loyalty, hasPaused, resumeAboveLoyalty: 50f));
        }

        [Fact]
        public void Pause_MergesRepeatedPausesInOrderWithoutDuplicates()
        {
            var store = new RebellionPauseStore();
            store.Pause("town_A", new[] { "building_walls", "building_market" });
            store.Pause("town_A", new[] { "building_market", "building_granary" });

            Assert.True(store.HasPaused("town_A"));
            Assert.True(store.TryTake("town_A", out List<string> ids));
            Assert.Equal(new[] { "building_walls", "building_market", "building_granary" }, ids);
            Assert.False(store.HasPaused("town_A"));
            Assert.False(store.TryTake("town_A", out _));
        }

        [Fact]
        public void Pause_IgnoresInvalidIds()
        {
            var store = new RebellionPauseStore();
            store.Pause("town_B", new[] { "", null, "bad,id", "bad:id", "building_walls" });
            store.Pause(null, new[] { "building_walls" });
            store.Pause("bad:town", new[] { "building_walls" });

            Assert.Equal(1, store.Count);
            Assert.True(store.TryTake("town_B", out List<string> ids));
            Assert.Equal(new[] { "building_walls" }, ids);
        }

        [Fact]
        public void Pause_WithEmptyQueueStillMarksSettlementPausedAndSurvivesSave()
        {
            var store = new RebellionPauseStore();
            store.Pause("town_A", new string[0]);
            store.Pause("town_B", new[] { "building_walls" });

            Assert.True(store.HasPaused("town_A"));

            RebellionPauseStore loaded = RebellionPauseStore.Deserialize(store.Serialize());
            Assert.Equal(2, loaded.Count);
            Assert.True(loaded.TryTake("town_A", out List<string> a));
            Assert.Empty(a);
            Assert.True(loaded.TryTake("town_B", out List<string> b));
            Assert.Equal(new[] { "building_walls" }, b);
        }

        [Fact]
        public void SerializeDeserialize_RoundTripsAllSettlements()
        {
            var store = new RebellionPauseStore();
            store.Pause("town_A", new[] { "building_walls", "building_market" });
            store.Pause("castle_B", new[] { "building_castle_barracks" });

            RebellionPauseStore loaded = RebellionPauseStore.Deserialize(store.Serialize());

            Assert.Equal(2, loaded.Count);
            Assert.True(loaded.TryTake("town_A", out List<string> a));
            Assert.Equal(new[] { "building_walls", "building_market" }, a);
            Assert.True(loaded.TryTake("castle_B", out List<string> b));
            Assert.Equal(new[] { "building_castle_barracks" }, b);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("garbage")]
        [InlineData(":no_key\n:")]
        [InlineData("bad,town:building_walls")]
        public void Deserialize_ToleratesMissingOrCorruptData(string data)
        {
            Assert.Equal(0, RebellionPauseStore.Deserialize(data).Count);
        }

        [Fact]
        public void Remove_DropsPausedQueue()
        {
            var store = new RebellionPauseStore();
            store.Pause("town_A", new[] { "building_walls" });
            store.Remove("town_A");

            Assert.False(store.HasPaused("town_A"));
        }
    }
}
