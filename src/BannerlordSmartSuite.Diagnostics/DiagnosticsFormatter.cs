using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using BannerlordSmartSuite.Core.Diagnostics;

namespace BannerlordSmartSuite.Diagnostics
{
    public static class DiagnosticsFormatter
    {
        public static string FormatReport(IReadOnlyList<DiagnosticEntry> entries, bool turkish)
        {
            if (entries == null || entries.Count == 0)
            {
                return turkish
                    ? "Henüz kaydedilmiş bir karar veya tanı kaydı bulunmuyor."
                    : "No diagnostic entries have been recorded yet.";
            }

            var sb = new StringBuilder();
            sb.AppendLine(turkish
                ? $"Son {entries.Count} karar kaydı:"
                : $"Recent {entries.Count} diagnostic entries:");
            sb.AppendLine();

            foreach (DiagnosticEntry entry in entries.OrderBy(e => e.Sequence).ThenBy(e => e.Timestamp))
            {
                string time = entry.Timestamp.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
                string module = string.IsNullOrWhiteSpace(entry.Module)
                    ? (turkish ? "Genel" : "General")
                    : entry.Module;

                sb.Append('[').Append(time).Append("] [").Append(module).Append("] ");
                sb.AppendLine(entry.Summary ?? string.Empty);

                if (!string.IsNullOrWhiteSpace(entry.Detail))
                {
                    string indented = entry.Detail
                        .Replace("\r\n", "\n")
                        .Replace("\r", "\n")
                        .Replace("\n", Environment.NewLine + "  ");
                    sb.Append("  ").AppendLine(indented);
                }
            }

            return sb.ToString().TrimEnd();
        }
    }
}
