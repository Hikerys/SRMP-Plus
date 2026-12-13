using System;
using System.Collections.Generic;

namespace SRMultiplayer
{
    internal sealed class ConsoleFilter
    {
        internal const string Prefix = "[SRMP+]";
        private readonly HashSet<string> blocked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private string previous;
        private string previousType;
        private int repeats;

        internal void SetEnabled(string name, bool enabled)
        {
            if (enabled) blocked.Remove(name);
            else blocked.Add(name);
        }

        // Log records have a timestamp followed by an optional channel, e.g. [12:35:10][CLIENT].
        internal static string Channel(string text)
        {
            if (!text.StartsWith(Prefix + "[", StringComparison.Ordinal)) return "";
            int start = text.IndexOf(']', Prefix.Length) + 1;
            if (start == 0 || start >= text.Length || text[start] != '[') return "";
            int end = text.IndexOf(']', start + 1);
            return end < 0 ? "" : text.Substring(start + 1, end - start - 1);
        }

        internal bool Accept(string type, string text, out int duplicates)
        {
            duplicates = 0;
            string channel = Channel(text);
            if (channel != "Console" && (blocked.Contains(type) || blocked.Contains(channel)))
                return false;

            if (text == previous && type == previousType && channel != "Console")
            {
                repeats++;
                return false;
            }
            duplicates = repeats;
            repeats = 0;
            previous = text;
            previousType = type;
            return true;
        }
    }
}
