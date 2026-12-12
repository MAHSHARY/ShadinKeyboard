using System;
using System.Collections.Generic;
using System.Text;

namespace ShadinKeyboard
{
    /// <summary>
    /// Native-grade Avro Phonetic (Banglish -> Bengali Unicode) engine.
    /// Supports standard OmicronLab Avro Phonetic rules including vowels, kars,
    /// conjuncts, fola (্য, ্ব, ্র), reph (র্), palatal/velar nasals, and atomic diffing.
    /// </summary>
    public class AvroPhoneticEngine
    {
        private enum TokenType
        {
            Vowel,
            Consonant,
            Modifier,
            Punctuation
        }

        private class PhoneticRule
        {
            public string Pattern { get; set; }
            public string Isolated { get; set; }
            public string Kar { get; set; }
            public TokenType Type { get; set; }
            public bool Inherent { get; set; }

            public PhoneticRule(string pattern, string isolated, string kar, TokenType type, bool inherent = false)
            {
                Pattern = pattern;
                Isolated = isolated;
                Kar = kar;
                Type = type;
                Inherent = inherent;
            }
        }

        private readonly List<PhoneticRule> rules = new List<PhoneticRule>();
        private readonly StringBuilder buffer = new StringBuilder();
        private string lastOutput = string.Empty;

        public AvroPhoneticEngine()
        {
            InitRules();
        }

        private void AddVowel(string pattern, string isolated, string kar, bool inherent = false)
        {
            rules.Add(new PhoneticRule(pattern, isolated, kar, TokenType.Vowel, inherent));
        }

        private void AddConsonant(string pattern, string output)
        {
            rules.Add(new PhoneticRule(pattern, output, output, TokenType.Consonant));
        }

        private void AddModifier(string pattern, string output)
        {
            rules.Add(new PhoneticRule(pattern, output, output, TokenType.Modifier));
        }

        private void AddPunctuation(string pattern, string output)
        {
            rules.Add(new PhoneticRule(pattern, output, output, TokenType.Punctuation));
        }

        private void InitRules()
        {
            // --- Vowels & Diphthongs ---
            AddVowel("rri", "ঋ", "ৃ");
            AddVowel("oo", "উ", "ু");
            AddVowel("ee", "ঈ", "ী");
            AddVowel("ii", "ঈ", "ী");
            AddVowel("uu", "ঊ", "ূ");
            AddVowel("oi", "ঐ", "ৈ");
            AddVowel("ou", "ঔ", "ৌ");
            AddVowel("au", "ঔ", "ৌ");
            AddVowel("ae", "অ্যা", "্যা");

            AddVowel("o", "অ", "", true);
            AddVowel("O", "ও", "ো");
            AddVowel("a", "আ", "া");
            AddVowel("A", "আ", "া");
            AddVowel("i", "ই", "ি");
            AddVowel("I", "ঈ", "ী");
            AddVowel("u", "উ", "ু");
            AddVowel("U", "ঊ", "ূ");
            AddVowel("e", "এ", "ে");
            AddVowel("E", "এ", "ে");

            // --- Special Conjuncts & Multi-char Consonants ---
            AddConsonant("nchh", "ঞ্ছ");
            AddConsonant("cch", "চ্ছ");
            AddConsonant("chh", "ছ");
            AddConsonant("kSh", "ক্ষ");
            AddConsonant("ksh", "ক্ষ");
            AddConsonant("jNG", "জ্ঞ");
            AddConsonant("jng", "জ্ঞ");
            AddConsonant("nch", "ঞ্চ");
            AddConsonant("njh", "ঞ্ঝ");
            AddConsonant("kh", "খ");
            AddConsonant("Kh", "খ");
            AddConsonant("gh", "ঘ");
            AddConsonant("Gh", "ঘ");
            AddConsonant("Ng", "ঙ");
            AddConsonant("ch", "ছ");
            AddConsonant("Ch", "ছ");
            AddConsonant("jh", "ঝ");
            AddConsonant("Jh", "ঝ");
            AddConsonant("NG", "ঞ");
            AddConsonant("Th", "ঠ");
            AddConsonant("Dh", "ঢ");
            AddConsonant("th", "থ");
            AddConsonant("dh", "ধ");
            AddConsonant("ph", "ফ");
            AddConsonant("Ph", "ফ");
            AddConsonant("bh", "ভ");
            AddConsonant("Bh", "ভ");
            AddConsonant("sh", "শ");
            AddConsonant("Sh", "ষ");
            AddConsonant("Rh", "ঢ়");
            AddConsonant("nc", "ঞ্চ");
            AddConsonant("nj", "ঞ্জ");
            AddConsonant("kx", "ক্ষ");
            AddConsonant("GG", "জ্ঞ");
            AddConsonant("t`", "ৎ");

            // Anusvara / Nasalization / Punctuation Modifiers
            AddModifier("ng", "ং");
            AddModifier("^", "ঁ");
            AddModifier("::", ":");
            AddModifier(":", "ঃ");
            AddModifier(",,", "্");

            // --- Single Consonants ---
            AddConsonant("k", "ক");
            AddConsonant("K", "ক");
            AddConsonant("g", "গ");
            AddConsonant("G", "গ");
            AddConsonant("c", "চ");
            AddConsonant("C", "ছ");
            AddConsonant("j", "জ");
            AddConsonant("J", "জ");
            AddConsonant("T", "ট");
            AddConsonant("D", "ড");
            AddConsonant("N", "ণ");
            AddConsonant("t", "ত");
            AddConsonant("d", "দ");
            AddConsonant("n", "ন");
            AddConsonant("p", "প");
            AddConsonant("P", "প");
            AddConsonant("f", "ফ");
            AddConsonant("F", "ফ");
            AddConsonant("b", "ব");
            AddConsonant("B", "ব");
            AddConsonant("v", "ভ");
            AddConsonant("V", "ভ");
            AddConsonant("m", "ম");
            AddConsonant("M", "ম");
            AddConsonant("z", "য");
            AddConsonant("Z", "য");
            AddConsonant("r", "র");
            AddConsonant("R", "ড়");
            AddConsonant("l", "ল");
            AddConsonant("L", "ল");
            AddConsonant("S", "ষ");
            AddConsonant("s", "স");
            AddConsonant("h", "হ");
            AddConsonant("H", "হ");
            AddConsonant("y", "য়");
            AddConsonant("Y", "য়");
            AddConsonant("w", "ও");
            AddConsonant("W", "ও");
            AddConsonant("x", "ক্স");
            AddConsonant("X", "ক্স");
            AddConsonant("q", "ক");
            AddConsonant("Q", "ক");

            // --- Digits ---
            AddPunctuation("0", "০");
            AddPunctuation("1", "১");
            AddPunctuation("2", "২");
            AddPunctuation("3", "৩");
            AddPunctuation("4", "৪");
            AddPunctuation("5", "৫");
            AddPunctuation("6", "৬");
            AddPunctuation("7", "৭");
            AddPunctuation("8", "৮");
            AddPunctuation("9", "৯");

            // --- Punctuation ---
            AddPunctuation("...", "...");
            AddPunctuation("..", ".");
            AddPunctuation(".", "।");

            // Sort longest pattern first for greedy matching
            rules.Sort((a, b) => b.Pattern.Length.CompareTo(a.Pattern.Length));
        }

        private static bool IsVowelChar(char c)
        {
            return c == 'a' || c == 'A' || c == 'e' || c == 'E' ||
                   c == 'i' || c == 'I' || c == 'o' || c == 'O' ||
                   c == 'u' || c == 'U';
        }

        /// <summary>
        /// Converts a complete Banglish string into Bengali Unicode.
        /// </summary>
        public string Convert(string input)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;

            StringBuilder sb = new StringBuilder();
            bool prevWasConsonant = false;
            bool prevWasVowel = false;
            int i = 0;

            while (i < input.Length)
            {
                // Backtick acts as an explicit phonetic separator (e.g. bo`i -> বই)
                if (input[i] == '`')
                {
                    prevWasConsonant = false;
                    prevWasVowel = false;
                    i++;
                    continue;
                }

                // Special handling for 'ng' before a velar consonant (k, kh, g, gh) -> ঙ্ + consonant
                if (i + 2 < input.Length && input[i] == 'n' && input[i + 1] == 'g')
                {
                    char nextCh = input[i + 2];
                    if (nextCh == 'k' || nextCh == 'K' || nextCh == 'g' || nextCh == 'G')
                    {
                        if (prevWasConsonant) sb.Append("্");
                        sb.Append("ঙ");
                        prevWasConsonant = true;
                        prevWasVowel = false;
                        i += 2;
                        continue;
                    }
                }

                // Special handling for 'w'/'W' after a vowel or at start when followed by a vowel -> ওয় + kar
                // Example: jawa -> যাওয়া, howa -> হওয়া, dewa -> দেওয়া, pawa -> পাওয়া
                if (!prevWasConsonant && (input[i] == 'w' || input[i] == 'W') &&
                    i + 1 < input.Length && IsVowelChar(input[i + 1]))
                {
                    sb.Append("ওয়");
                    prevWasConsonant = true;
                    prevWasVowel = false;
                    i++;
                    continue;
                }

                PhoneticRule matched = null;
                foreach (var rule in rules)
                {
                    if (i + rule.Pattern.Length <= input.Length &&
                        string.CompareOrdinal(input, i, rule.Pattern, 0, rule.Pattern.Length) == 0)
                    {
                        matched = rule;
                        break;
                    }
                }

                if (matched == null)
                {
                    sb.Append(input[i]);
                    prevWasConsonant = false;
                    prevWasVowel = false;
                    i++;
                    continue;
                }

                if (matched.Type == TokenType.Vowel)
                {
                    if (prevWasConsonant)
                    {
                        if (!matched.Inherent)
                        {
                            sb.Append(matched.Kar);
                        }
                    }
                    else if (prevWasVowel && matched.Inherent)
                    {
                        // 'o' directly after a vowel -> 'ও' (e.g., dao -> দাও, khao -> খাও, dio -> দিও, keo -> কেও)
                        sb.Append("ও");
                    }
                    else
                    {
                        sb.Append(matched.Isolated);
                    }
                    prevWasConsonant = false;
                    prevWasVowel = true;
                }
                else if (matched.Type == TokenType.Consonant)
                {
                    // 'y' or 'Y' directly after a consonant becomes jo-fola (্য)
                    if (prevWasConsonant && (matched.Pattern == "y" || matched.Pattern == "Y"))
                    {
                        sb.Append("্য");
                        prevWasConsonant = true;
                    }
                    // 'w' or 'W' directly after a consonant becomes bo-fola (্ব)
                    else if (prevWasConsonant && (matched.Pattern == "w" || matched.Pattern == "W"))
                    {
                        sb.Append("্ব");
                        prevWasConsonant = true;
                    }
                    else
                    {
                        if (prevWasConsonant)
                        {
                            sb.Append("্");
                        }
                        sb.Append(matched.Isolated);
                        prevWasConsonant = true;
                    }
                    prevWasVowel = false;
                }
                else if (matched.Type == TokenType.Modifier)
                {
                    sb.Append(matched.Isolated);
                    prevWasConsonant = false;
                    prevWasVowel = false;
                }
                else // Punctuation
                {
                    sb.Append(matched.Isolated);
                    prevWasConsonant = false;
                    prevWasVowel = false;
                }

                i += matched.Pattern.Length;
            }

            return sb.ToString();
        }

        public void Clear()
        {
            buffer.Clear();
            lastOutput = string.Empty;
        }

        public bool ProcessKey(uint vkCode, bool isShift, bool isCaps, Action<string, int> sendReplacement)
        {
            if (vkCode == NativeInterop.VK_BACK)
            {
                if (buffer.Length > 0)
                {
                    buffer.Remove(buffer.Length - 1, 1);
                    EmitDiff(sendReplacement);
                    return true;
                }
                lastOutput = string.Empty;
                return false;
            }

            // Clear phonetic buffer on navigation / editing keys
            if (vkCode == NativeInterop.VK_RETURN || vkCode == NativeInterop.VK_TAB ||
                vkCode == NativeInterop.VK_ESCAPE || vkCode == NativeInterop.VK_SPACE ||
                vkCode == NativeInterop.VK_DELETE ||
                (vkCode >= 0x21 && vkCode <= 0x28)) // PageUp, PageDown, End, Home, Left, Up, Right, Down
            {
                Clear();
                return false;
            }

            if (IsModifierOrLockKey(vkCode))
            {
                return false;
            }

            char ch = VkToAsciiChar(vkCode, isShift, isCaps);
            if (ch == '\0' || ch == ' ')
            {
                Clear();
                return false;
            }

            if (IsAvroChar(ch))
            {
                buffer.Append(ch);
                if (buffer.Length > 64)
                {
                    Clear();
                    buffer.Append(ch);
                }
                EmitDiff(sendReplacement);
                return true;
            }

            Clear();
            return false;
        }

        private void EmitDiff(Action<string, int> sendReplacement)
        {
            string newOutput = Convert(buffer.ToString());
            int commonLen = 0;
            int minLen = Math.Min(lastOutput.Length, newOutput.Length);
            while (commonLen < minLen && lastOutput[commonLen] == newOutput[commonLen])
            {
                commonLen++;
            }

            int backspaces = lastOutput.Length - commonLen;
            string toSend = newOutput.Substring(commonLen);

            lastOutput = newOutput;
            sendReplacement(toSend, backspaces);
        }

        private static bool IsModifierOrLockKey(uint vkCode)
        {
            return vkCode == 0x10 || vkCode == 0xA0 || vkCode == 0xA1 || // Shift
                   vkCode == 0x11 || vkCode == 0xA2 || vkCode == 0xA3 || // Ctrl
                   vkCode == 0x12 || vkCode == 0xA4 || vkCode == 0xA5 || // Alt
                   vkCode == 0x5B || vkCode == 0x5C ||                   // Win
                   vkCode == 0x14 || vkCode == 0x90 || vkCode == 0x91 || // Caps/Num/Scroll Lock
                   vkCode == 0x13 || vkCode == 0x2C;                     // Pause / PrintScreen
        }

        private static bool IsAvroChar(char ch)
        {
            return (ch >= 'a' && ch <= 'z') ||
                   (ch >= 'A' && ch <= 'Z') ||
                   (ch >= '0' && ch <= '9') ||
                   ch == '.' || ch == ':' || ch == '^' || ch == '`' || ch == ',';
        }

        private static char VkToAsciiChar(uint vkCode, bool isShift, bool isCaps)
        {
            bool effectiveUpper = isShift ^ isCaps;

            // Letters A-Z
            if (vkCode >= 65 && vkCode <= 90)
            {
                char baseCh = (char)vkCode;
                return effectiveUpper ? baseCh : char.ToLowerInvariant(baseCh);
            }

            // Digits 0-9 (top row)
            if (vkCode >= 48 && vkCode <= 57)
            {
                if (!isShift) return (char)vkCode;
                switch (vkCode)
                {
                    case 54: return '^'; // Shift+6
                    default: return '\0';
                }
            }

            // Numpad 0-9
            if (vkCode >= 96 && vkCode <= 105)
            {
                return (char)('0' + (vkCode - 96));
            }

            switch (vkCode)
            {
                case 32: return ' ';
                case 190: return isShift ? '\0' : '.';
                case 188: return isShift ? '\0' : ',';
                case 186: return isShift ? ':' : '\0'; // Semicolon / Colon
                case 192: return isShift ? '\0' : '`'; // Backtick
                default: return '\0';
            }
        }
    }
}
