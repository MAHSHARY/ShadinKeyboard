using System;
using System.Collections.Generic;
using System.Text;

namespace ShadinKeyboard
{
    public enum LayoutMode
    {
        English = 0,
        BijoyUnicode = 1,
        BijoyClassic = 2,
        AvroPhonetic = 3
    }

    public class KeyEntry
    {
        public string Normal { get; set; }
        public string Shift { get; set; }

        public KeyEntry(string normal, string shift)
        {
            Normal = normal;
            Shift = shift;
        }
    }

    public class JukRule
    {
        public string Seq { get; set; }
        public string Out { get; set; }

        public JukRule(string seq, string outStr)
        {
            Seq = seq;
            Out = outStr;
        }
    }

    public class LayoutEngine
    {
        public LayoutMode CurrentMode { get; set; }

        private readonly Dictionary<int, KeyEntry> unicodeKeys = new Dictionary<int, KeyEntry>();
        private readonly Dictionary<int, KeyEntry> classicKeys = new Dictionary<int, KeyEntry>();
        private readonly List<JukRule> unicodeJuks = new List<JukRule>();
        private readonly List<JukRule> classicJuks = new List<JukRule>();

        private StringBuilder rollingQueue = new StringBuilder();
        private const int MaxQueueLength = 20;

        private char pendingPreVowel = '\0';
        private readonly AvroPhoneticEngine avroEngine = new AvroPhoneticEngine();

        public LayoutEngine()
        {
            CurrentMode = LayoutMode.English;
            InitUnicodeKeys();
            InitClassicKeys();
            InitUnicodeJuks();
            InitClassicJuks();
        }

        private void AddUnicodeKey(int vk, string normal, string shift)
        {
            unicodeKeys[vk] = new KeyEntry(normal, shift);
        }

        private void AddClassicKey(int vk, string normal, string shift)
        {
            classicKeys[vk] = new KeyEntry(normal, shift);
        }

        private void InitUnicodeKeys()
        {
            AddUnicodeKey(48, "০", ")");
            AddUnicodeKey(49, "১", "!");
            AddUnicodeKey(50, "২", "৥");
            AddUnicodeKey(51, "৩", "#");
            AddUnicodeKey(52, "৪", "৳");
            AddUnicodeKey(53, "৫", "%");
            AddUnicodeKey(54, "৬", "঳");
            AddUnicodeKey(55, "৭", "ঁ");
            AddUnicodeKey(56, "৮", "*");
            AddUnicodeKey(57, "৯", "(");

            AddUnicodeKey(81, "ঙ", "ং");   // Q
            AddUnicodeKey(87, "য", "য়");   // W
            AddUnicodeKey(69, "ড", "ঢ");   // E
            AddUnicodeKey(82, "প", "ফ");   // R
            AddUnicodeKey(84, "ট", "ঠ");   // T
            AddUnicodeKey(89, "চ", "ছ");   // Y
            AddUnicodeKey(85, "জ", "ঝ");   // U
            AddUnicodeKey(73, "হ", "ঞ");   // I
            AddUnicodeKey(79, "গ", "ঘ");   // O
            AddUnicodeKey(80, "ড়", "ঢ়");   // P

            AddUnicodeKey(65, "ৃ", "র্");   // A
            AddUnicodeKey(83, "ু", "ূ");   // S
            AddUnicodeKey(68, "ি", "ী");   // D
            AddUnicodeKey(70, "া", "অ");   // F
            AddUnicodeKey(71, "্", "।");   // G (Link key / Hasanta)
            AddUnicodeKey(72, "ব", "ভ");   // H
            AddUnicodeKey(74, "ক", "খ");   // J
            AddUnicodeKey(75, "ত", "থ");   // K
            AddUnicodeKey(76, "দ", "ধ");   // L

            AddUnicodeKey(90, "্র", "্য");   // Z
            AddUnicodeKey(88, "ও", "ৗ");   // X
            AddUnicodeKey(67, "ে", "ৈ");   // C
            AddUnicodeKey(86, "র", "ল");   // V
            AddUnicodeKey(66, "ন", "ণ");   // B
            AddUnicodeKey(77, "ম", "শ");   // M
            AddUnicodeKey(78, "স", "ষ");   // N

            AddUnicodeKey(32, " ", " ");
            AddUnicodeKey(189, "-", "Ñ");
            AddUnicodeKey(192, "‘", "“");
            AddUnicodeKey(220, "ৎ", "ঃ");
            AddUnicodeKey(222, "’", "”");
        }

        private void InitClassicKeys()
        {
            AddClassicKey(48, "0", ")");
            AddClassicKey(49, "1", "!");
            AddClassicKey(50, "2", "@");
            AddClassicKey(51, "3", "#");
            AddClassicKey(52, "4", "$");
            AddClassicKey(53, "5", "%");
            AddClassicKey(54, "6", "^");
            AddClassicKey(55, "7", "u");
            AddClassicKey(56, "8", "*");
            AddClassicKey(57, "9", "(");

            AddClassicKey(81, "O", "s");   // Q
            AddClassicKey(87, "h", "q");   // W
            AddClassicKey(69, "W", "X");   // E
            AddClassicKey(82, "c", "d");   // R
            AddClassicKey(84, "U", "V");   // T
            AddClassicKey(89, "P", "Q");   // Y
            AddClassicKey(85, "R", "S");   // U
            AddClassicKey(73, "n", "T");   // I
            AddClassicKey(79, "M", "N");   // O
            AddClassicKey(80, "o", "p");   // P

            AddClassicKey(65, "„", "©");   // A
            AddClassicKey(83, "y", "~");   // S
            AddClassicKey(68, "w", "x");   // D
            AddClassicKey(70, "v", "A");   // F
            AddClassicKey(71, "&", "|");   // G
            AddClassicKey(72, "e", "f");   // H
            AddClassicKey(74, "K", "L");   // J
            AddClassicKey(75, "Z", "_");   // K
            AddClassicKey(76, "`", "a");   // L

            AddClassicKey(90, "ª", "¨");   // Z
            AddClassicKey(88, "I", "Š");   // X
            AddClassicKey(67, "‡", "‰");   // C
            AddClassicKey(86, "i", "j");   // V
            AddClassicKey(66, "b", "Y");   // B
            AddClassicKey(77, "g", "k");   // M
            AddClassicKey(78, "m", "l");   // N

            AddClassicKey(32, " ", " ");
            AddClassicKey(188, ",", ",");
            AddClassicKey(190, ".", ".");
            AddClassicKey(189, "-", "Ñ");
            AddClassicKey(192, "Ô", "Ò");
            AddClassicKey(220, "r", "t");
            AddClassicKey(222, "Õ", "Ó");
        }

        private void InitUnicodeJuks()
        {
            unicodeJuks.Add(new JukRule("্ি", "ই"));
            unicodeJuks.Add(new JukRule("্ী", "ঈ"));
            unicodeJuks.Add(new JukRule("্ু", "উ"));
            unicodeJuks.Add(new JukRule("্ূ", "ঊ"));
            unicodeJuks.Add(new JukRule("্ৃ", "ঋ"));
            unicodeJuks.Add(new JukRule("্ে", "এ"));
            unicodeJuks.Add(new JukRule("্ৈ", "ঐ"));
            unicodeJuks.Add(new JukRule("্ৗ", "ঔ"));
            unicodeJuks.Add(new JukRule("ৌ", "ৌ"));
            unicodeJuks.Add(new JukRule("ো", "ো"));
            unicodeJuks.Add(new JukRule("্া", "আ"));
            unicodeJuks.Add(new JukRule("অা", "আ"));
            unicodeJuks.Add(new JukRule("েঁৗ", "ৌঁ"));
            unicodeJuks.Add(new JukRule("েঁা", "োঁ"));
            unicodeJuks.Add(new JukRule("ঁা", "াঁ"));
            unicodeJuks.Add(new JukRule("ঁু", "ুঁ"));
            unicodeJuks.Add(new JukRule("ঁূ", "ূঁ"));
            unicodeJuks.Add(new JukRule("ঁৃ", "ৃঁ"));
            unicodeJuks.Add(new JukRule("র‌্য", "র‌্য"));
            unicodeJuks.Add(new JukRule("্্", "্‌"));
            unicodeJuks.Add(new JukRule("ু্র", "্রু"));
            unicodeJuks.Add(new JukRule("ু্য", "্যু"));
            unicodeJuks.Add(new JukRule("ূ্র", "্রূ"));
            unicodeJuks.Add(new JukRule("ূ্য", "্যূ"));
            unicodeJuks.Add(new JukRule("ৃ্র", "্রৃ"));
            unicodeJuks.Add(new JukRule("ৃ্য", "্যৃ"));
            unicodeJuks.Add(new JukRule("েো", "ো"));
            unicodeJuks.Add(new JukRule("েৌ", "ৌ"));
            unicodeJuks.Add(new JukRule(" ু", " ‍ু"));
            unicodeJuks.Add(new JukRule(" ূ", " ‍ূ"));
            unicodeJuks.Add(new JukRule(" ৃ", " ‍ৃ"));
            unicodeJuks.Add(new JukRule(" ”", " “"));
            unicodeJuks.Add(new JukRule(" ’", " ‘"));
            unicodeJuks.Add(new JukRule("র‌ে্য", "র‌্যে"));
            unicodeJuks.Add(new JukRule("র‌ৈ্য", "র‌্যৈ"));

            unicodeJuks.Sort((a, b) => b.Seq.Length.CompareTo(a.Seq.Length));
        }

        private void InitClassicJuks()
        {
            classicJuks.Add(new JukRule("&v", "Av"));
            classicJuks.Add(new JukRule("&w", "B"));
            classicJuks.Add(new JukRule("&x", "C"));
            classicJuks.Add(new JukRule("&y", "D"));
            classicJuks.Add(new JukRule("&~", "E"));
            classicJuks.Add(new JukRule("&„", "F"));
            classicJuks.Add(new JukRule("&‡", "G"));
            classicJuks.Add(new JukRule("&‰", "H"));
            classicJuks.Add(new JukRule("&Š", "J"));
            classicJuks.Add(new JukRule("K&K", "°"));
            classicJuks.Add(new JukRule("K&U", "±"));
            classicJuks.Add(new JukRule("K&l", "²"));
            classicJuks.Add(new JukRule("K&Z", "³"));
            classicJuks.Add(new JukRule("K&g", "´"));
            classicJuks.Add(new JukRule("K&i", "µ"));
            classicJuks.Add(new JukRule("M&a", "¸"));
            classicJuks.Add(new JukRule("M&b", "¹"));
            classicJuks.Add(new JukRule("P&P", "Á"));
            classicJuks.Add(new JukRule("P&Q", "Â"));
            classicJuks.Add(new JukRule("R&R", "Å"));
            classicJuks.Add(new JukRule("R&_", "Ç"));
            classicJuks.Add(new JukRule("U&U", "Î"));
            classicJuks.Add(new JukRule("b&Z", "ß"));
            classicJuks.Add(new JukRule("b&`", "ã"));
            classicJuks.Add(new JukRule("b&a", "å"));
            classicJuks.Add(new JukRule("b&b", "æ"));
            classicJuks.Add(new JukRule("m&K", "¢"));
            classicJuks.Add(new JukRule("m&U", "¤"));
            classicJuks.Add(new JukRule("m&Z", "¦"));

            classicJuks.Sort((a, b) => b.Seq.Length.CompareTo(a.Seq.Length));
        }

        public bool ProcessKey(uint vkCode, bool isShift, bool isCaps, Action<string, int> sendReplacement)
        {
            if (CurrentMode == LayoutMode.English)
            {
                ClearQueue();
                return false;
            }

            if (CurrentMode == LayoutMode.AvroPhonetic)
            {
                return avroEngine.ProcessKey(vkCode, isShift, isCaps, sendReplacement);
            }

            Dictionary<int, KeyEntry> keyMap = (CurrentMode == LayoutMode.BijoyUnicode) ? unicodeKeys : classicKeys;
            List<JukRule> jukRules = (CurrentMode == LayoutMode.BijoyUnicode) ? unicodeJuks : classicJuks;

            int key = (int)vkCode;
            if (!keyMap.ContainsKey(key))
            {
                if (vkCode == NativeInterop.VK_BACK || vkCode == NativeInterop.VK_RETURN ||
                    vkCode == NativeInterop.VK_TAB || vkCode == NativeInterop.VK_ESCAPE ||
                    vkCode == NativeInterop.VK_DELETE ||
                    (vkCode >= 0x21 && vkCode <= 0x28))
                {
                    ClearQueue();
                }
                return false;
            }

            bool effectiveShift = isShift ^ isCaps;
            KeyEntry entry = keyMap[key];
            string mappedChar = effectiveShift ? entry.Shift : entry.Normal;

            if (string.IsNullOrEmpty(mappedChar))
            {
                ClearQueue();
                return false;
            }

            if (CurrentMode == LayoutMode.BijoyUnicode)
            {
                if (mappedChar == "ি" || mappedChar == "ে" || mappedChar == "ৈ")
                {
                    string currentQue = rollingQueue.ToString();
                    if (currentQue.EndsWith("্"))
                    {
                        AppendToQueue(mappedChar);
                        if (CheckAndApplyJuk(jukRules, sendReplacement))
                            return true;
                    }

                    pendingPreVowel = mappedChar[0];
                    AppendToQueue(mappedChar);
                    sendReplacement(mappedChar, 0);
                    return true;
                }

                if (IsBengaliConsonant(mappedChar))
                {
                    if (pendingPreVowel != '\0')
                    {
                        char pv = pendingPreVowel;
                        pendingPreVowel = '\0';

                        string reordered = mappedChar + pv;

                        if (rollingQueue.Length > 0)
                            rollingQueue.Remove(rollingQueue.Length - 1, 1);
                        AppendToQueue(reordered);

                        sendReplacement(reordered, 1);
                        return true;
                    }

                    // Conjunct with preceding pre-vowel (e.g. 'ি'+'ন'+'্'+'ত' -> 'ন্তি', 'ি'+'ষ'+'্'+'ট' -> 'ষ্টি')
                    if (rollingQueue.Length >= 2 &&
                        rollingQueue[rollingQueue.Length - 1] == '্' &&
                        IsPreVowel(rollingQueue[rollingQueue.Length - 2]))
                    {
                        char pv = rollingQueue[rollingQueue.Length - 2];
                        rollingQueue.Remove(rollingQueue.Length - 2, 2);

                        string replacement = "্" + mappedChar + pv;
                        AppendToQueue(replacement);
                        sendReplacement(replacement, 2);
                        return true;
                    }
                }

                // R-fola ('্র') or J-fola ('্য') right after Consonant+PreVowel (e.g. 'ে'+'প'+'্র' -> 'প্রে', 'ি'+'প'+'্র' -> 'প্রি')
                if ((mappedChar == "্র" || mappedChar == "্য") &&
                    pendingPreVowel == '\0' &&
                    rollingQueue.Length >= 2 &&
                    IsPreVowel(rollingQueue[rollingQueue.Length - 1]))
                {
                    char pv = rollingQueue[rollingQueue.Length - 1];
                    rollingQueue.Remove(rollingQueue.Length - 1, 1);

                    string replacement = mappedChar + pv;
                    AppendToQueue(replacement);
                    sendReplacement(replacement, 1);
                    return true;
                }

                pendingPreVowel = '\0';
            }

            AppendToQueue(mappedChar);

            if (CheckAndApplyJuk(jukRules, sendReplacement))
            {
                return true;
            }

            sendReplacement(mappedChar, 0);
            return true;
        }

        private bool CheckAndApplyJuk(List<JukRule> jukRules, Action<string, int> sendReplacement)
        {
            string currentQue = rollingQueue.ToString();
            foreach (var rule in jukRules)
            {
                if (currentQue.EndsWith(rule.Seq))
                {
                    int backspaces = rule.Seq.Length - 1;

                    rollingQueue.Remove(rollingQueue.Length - rule.Seq.Length, rule.Seq.Length);
                    rollingQueue.Append(rule.Out);

                    sendReplacement(rule.Out, backspaces);
                    return true;
                }
            }
            return false;
        }

        private void AppendToQueue(string s)
        {
            rollingQueue.Append(s);
            if (rollingQueue.Length > MaxQueueLength)
            {
                rollingQueue.Remove(0, rollingQueue.Length - MaxQueueLength);
            }
        }

        public void ClearQueue()
        {
            rollingQueue.Clear();
            pendingPreVowel = '\0';
            avroEngine.Clear();
        }

        private static bool IsPreVowel(char c)
        {
            return c == 'ি' || c == 'ে' || c == 'ৈ';
        }

        private static bool IsBengaliConsonant(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            char c = s[0];
            return (c >= '\u0995' && c <= '\u09B9') || (c >= '\u09DC' && c <= '\u09DF') || c == '\u09CE';
        }
    }
}
