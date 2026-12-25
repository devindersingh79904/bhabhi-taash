using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Bhabhi.Core.Randomness;

namespace Bhabhi.Core.Profile
{
    public static class PlayerNames
    {
        // At most six letters, so they fit beside a seat without being cut off.
        private static readonly string[] Pool =
        {
            "Aarav", "Aisha", "Amar", "Ananya", "Arjun", "Deepa", "Farhan", "Gurnam", "Harman", "Imran", "Isha", "Jasmin", "Kabir", "Kavita",
            "Manjit", "Meera", "Neha", "Nisha", "Priya", "Rahul", "Ravi", "Riya", "Rohan", "Sana", "Simran", "Sunita", "Vikram", "Zoya",
        };

        private static readonly HashSet<string> Women = new HashSet<string>
        {
            "Aisha", "Ananya", "Deepa", "Isha", "Jasmin", "Kavita", "Meera", "Neha", "Nisha", "Priya", "Riya", "Sana", "Simran", "Sunita", "Zoya",
        };

        /// <summary>Whether a bot of this name is drawn as a woman.</summary>
        public static bool IsWoman(string botName) => Women.Contains(botName);

        /// <summary>Different names in random order, never <paramref name="taken"/>.</summary>
        public static IReadOnlyList<string> PickRandom(int count, IRandomSource rng, string taken = null)
        {
            List<string> left = Pool.Where(n => !string.Equals(n, taken, StringComparison.OrdinalIgnoreCase)).ToList();
            var picked = new List<string>(count);
            while (picked.Count < count)
            {
                int index = rng.NextNonNegativeBelow(left.Count);
                picked.Add(left[index]);
                left.RemoveAt(index);
            }
            return picked;
        }

        /// <summary>Trims, drops control characters and broken surrogates, and caps the length; null when nothing visible remains.</summary>
        public static string Clean(string raw)
        {
            if (raw == null) return null;
            string text = new string(raw.Where((c, i) => !char.IsControl(c) && !IsBrokenSurrogate(raw, i)).ToArray()).Trim();
            text = Shorten(text, PlayerProfile.MaxNameLength);
            // Joiners stay inside names because Indic scripts need them, but a name of only joiners is blank.
            return text.All(c => char.IsWhiteSpace(c) || char.GetUnicodeCategory(c) == UnicodeCategory.Format) ? null : text;
        }

        /// <summary>Blank names become "Player N"; duplicates get a numeric suffix. Order is preserved.</summary>
        public static IReadOnlyList<string> Resolve(IReadOnlyList<string> raw)
        {
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var resolved = new List<string>(raw.Count);
            for (int i = 0; i < raw.Count; i++)
            {
                string baseName = Clean(raw[i]) ?? "Player " + (i + 1);
                string name = baseName;
                for (int n = 2; !used.Add(name); n++) name = Shorten(baseName, PlayerProfile.MaxNameLength - 1 - n.ToString(CultureInfo.InvariantCulture).Length) + " " + n;
                resolved.Add(name);
            }
            return resolved;
        }

        private static string Shorten(string text, int max)
        {
            if (text.Length <= max) return text;
            int cut = char.IsHighSurrogate(text[max - 1]) ? max - 1 : max;
            return text.Substring(0, cut).TrimEnd();
        }

        private static bool IsBrokenSurrogate(string s, int i)
        {
            if (char.IsHighSurrogate(s[i])) return i + 1 >= s.Length || !char.IsLowSurrogate(s[i + 1]);
            return char.IsLowSurrogate(s[i]) && (i == 0 || !char.IsHighSurrogate(s[i - 1]));
        }
    }
}
