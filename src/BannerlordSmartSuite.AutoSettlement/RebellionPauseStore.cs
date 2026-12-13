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
        /// <summary>Loyalty is recovering: keep the queue empty, change nothing.</summary>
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

        public static RebellionPauseAction Decide(bool featureEnabled, float loyalty, bool hasPausedQueue)
        {
            if (!featureEnabled)
            {
                return hasPausedQueue ? RebellionPauseAction.Resume : RebellionPauseAction.Normal;
            }

            if (loyalty < PauseBelowLoyalty)
            {
                return RebellionPauseAction.Pause;
            }

            if (loyalty <= ResumeAboveLoyalty)
            {
                return RebellionPauseAction.Hold;
            }

            return hasPausedQueue ? RebellionPauseAction.Resume : RebellionPauseAction.Normal;
        }
    }

    /// <summary>
    /// Remembers, per settlement, which buildings were in the construction queue when it was paused for
    /// rebellion risk, so the same queue (including manual choices) can be restored once loyalty recovers.
    /// Keyed by settlement StringId; values are building type StringIds in queue order.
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
        /// Adds buildings to the settlement's paused queue, keeping earlier entries first and skipping duplicates.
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

            if (queue.Count > 0)
            {
                _paused[settlementId] = queue;
            }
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
                if (entry.Value == null || entry.Value.Count == 0)
                {
                    continue;
                }

                if (sb.Length > 0)
                {
                    sb.Append(EntrySeparator);
                }

                sb.Append(entry.Key).Append(KeySeparator).Append(string.Join(ValueSeparator.ToString(), entry.Value));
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
                if (sep <= 0 || sep == line.Length - 1)
                {
                    continue;
                }

                string settlementId = line.Substring(0, sep).Trim();
                string[] ids = line.Substring(sep + 1).Split(ValueSeparator);
                for (int i = 0; i < ids.Length; i++)
                {
                    ids[i] = ids[i].Trim();
                }

                store.Pause(settlementId, ids);
            }

            return store;
        }

        private static bool IsValidId(string id)
        {
            return !string.IsNullOrEmpty(id)
                && id.IndexOf(EntrySeparator) < 0
                && id.IndexOf(KeySeparator) < 0
                && id.IndexOf(ValueSeparator) < 0
                && id.Trim().Length == id.Length;
        }
    }
}
