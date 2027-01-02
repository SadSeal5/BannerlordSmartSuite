using System;
using System.Collections.Generic;
using System.Text;

namespace BannerlordSmartSuite.AutoSettlement
{
    public enum RebellionPauseAction
    {
        /// <summary>No pause logic applies: run the normal auto-queue.</summary>
        Normal,
        /// <summary>Loyalty is critical: move the construction queue aside so daily festivals run.</summary>
        Pause,
        /// <summary>Loyalty is recovering after a pause: keep the queue as it is, change nothing.</summary>
        Hold,
        /// <summary>Rebellion risk has passed (or the feature was turned off): put the paused queue back.</summary>
        Resume
    }

    /// <summary>
    /// Pure decision rules for the emergency rebellion queue pause (no game references, unit-tested).
    /// </summary>
    public static class RebellionPausePolicy
    {
        public const float PauseBelowLoyalty = 25f;
        public const float ResumeAboveLoyalty = 35f;

        /// <summary>
        /// Upper bound for the resume threshold. Loyalty never exceeds 100 and MCM allows a critical threshold plus
        /// hysteresis of up to 125, so without a cap a paused settlement could stay paused forever.
        /// </summary>
        public const float MaxResumeAboveLoyalty = 90f;

        /// <summary>
        /// Loyalty a paused settlement must exceed before its queue comes back. The daily project logic keeps
        /// Festivals and Games until loyalty passes the critical threshold plus hysteresis, and festivals only
        /// run while the queue is empty, so the queue stays paused until then (never below 35, never above 90).
        /// </summary>
        public static float ResolveResumeThreshold(float loyaltyCriticalThreshold, float dailyProjectHysteresis)
        {
            float threshold = loyaltyCriticalThreshold + Math.Max(0f, dailyProjectHysteresis);
            return Math.Min(MaxResumeAboveLoyalty, Math.Max(ResumeAboveLoyalty, threshold));
        }

        /// <param name="featureEnabled">The pause applies to this settlement (setting on and the settlement is a town, not a castle).</param>
        /// <param name="isPaused">The settlement was paused earlier (loyalty fell below 25) and has not resumed yet.</param>
        /// <param name="resumeAboveLoyalty">Loyalty a paused settlement must exceed to resume (see <see cref="ResolveResumeThreshold"/>).</param>
        public static RebellionPauseAction Decide(bool featureEnabled, float loyalty, bool isPaused, float resumeAboveLoyalty = ResumeAboveLoyalty)
        {
            if (!featureEnabled)
            {
                return isPaused ? RebellionPauseAction.Resume : RebellionPauseAction.Normal;
            }

            if (float.IsNaN(loyalty))
            {
                return isPaused ? RebellionPauseAction.Hold : RebellionPauseAction.Normal;
            }

            if (loyalty < PauseBelowLoyalty)
            {
                return RebellionPauseAction.Pause;
            }

            // The band between 25 and the resume threshold is hysteresis for a paused settlement only.
            // A settlement that never fell below 25 keeps auto-building there (many towns sit in this band for long periods).
            if (loyalty <= Math.Max(PauseBelowLoyalty, resumeAboveLoyalty))
            {
                return isPaused ? RebellionPauseAction.Hold : RebellionPauseAction.Normal;
            }

            return isPaused ? RebellionPauseAction.Resume : RebellionPauseAction.Normal;
        }
    }

    /// <summary>
    /// Remembers, per settlement, which buildings were in the construction queue when it was paused for
    /// rebellion risk, so the same queue (including manual choices) can be restored once loyalty recovers.
    /// Keyed by settlement StringId; values are building type StringIds in queue order.
    /// A settlement whose queue was empty when it was paused is still recorded (with an empty list),
    /// so it stays in the paused state until loyalty recovers.
    /// Serialized to a single string so the save data stays a plain primitive.
    /// </summary>
    public sealed class RebellionPauseStore
    {
        private const char EntrySeparator = '\n';
        private const char KeySeparator = ':';
        private const char ValueSeparator = ',';

        private readonly Dictionary<string, List<string>> _paused = new Dictionary<string, List<string>>(StringComparer.Ordinal);

        public int Count => _paused.Count;

        public bool HasPaused(string settlementId)
        {
            return IsValidId(settlementId) && _paused.ContainsKey(settlementId);
        }

        /// <summary>
        /// Marks the settlement as paused and adds buildings to its paused queue, keeping earlier entries first
        /// and skipping duplicates. An empty list still marks the settlement as paused.
        /// </summary>
        public void Pause(string settlementId, IEnumerable<string> buildingTypeIds)
        {
            if (!IsValidId(settlementId) || buildingTypeIds == null)
            {
                return;
            }

            if (!_paused.TryGetValue(settlementId, out List<string> queue))
            {
                queue = new List<string>();
            }

            foreach (string id in buildingTypeIds)
            {
                if (IsValidId(id) && !queue.Contains(id))
                {
                    queue.Add(id);
                }
            }

            _paused[settlementId] = queue;
        }

        /// <summary>
        /// Removes and returns the paused queue of a settlement.
        /// </summary>
        public bool TryTake(string settlementId, out List<string> buildingTypeIds)
        {
            buildingTypeIds = null;
            if (!IsValidId(settlementId) || !_paused.TryGetValue(settlementId, out List<string> queue))
            {
                return false;
            }

            _paused.Remove(settlementId);
            buildingTypeIds = queue;
            return true;
        }

        public void Remove(string settlementId)
        {
            if (IsValidId(settlementId))
            {
                _paused.Remove(settlementId);
            }
        }

        public string Serialize()
        {
            var sb = new StringBuilder();
            foreach (KeyValuePair<string, List<string>> entry in _paused)
            {
                if (sb.Length > 0)
                {
                    sb.Append(EntrySeparator);
                }

                sb.Append(entry.Key).Append(KeySeparator);
                if (entry.Value != null)
                {
                    sb.Append(string.Join(ValueSeparator.ToString(), entry.Value));
                }
            }

            return sb.ToString();
        }

        public static RebellionPauseStore Deserialize(string data)
        {
            var store = new RebellionPauseStore();
            if (string.IsNullOrEmpty(data))
            {
                return store;
            }

            foreach (string line in data.Split(EntrySeparator))
            {
                int sep = line.IndexOf(KeySeparator);
                if (sep <= 0)
                {
                    continue;
                }

                string settlementId = line.Substring(0, sep).Trim();
                string values = line.Substring(sep + 1).Trim();
                string[] ids = values.Length == 0 ? new string[0] : values.Split(ValueSeparator);
                for (int i = 0; i < ids.Length; i++)
                {
                    ids[i] = ids[i].Trim();
                }

                store.Pause(settlementId, ids);
            }

            return store;
        }

        internal static bool IsValidId(string id)
        {
            return !string.IsNullOrEmpty(id)
                && id.IndexOf(EntrySeparator) < 0
                && id.IndexOf(KeySeparator) < 0
                && id.IndexOf(ValueSeparator) < 0
                && id.Trim().Length == id.Length;
        }
    }
}
