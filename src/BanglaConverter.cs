using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace ShadinKeyboard
{
    public static class BanglaConverter
    {
        private static readonly Dictionary<string, string> AnsiToUniMap = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> UniToAnsiMap = new Dictionary<string, string>();

        static BanglaConverter()
        {
            InitMaps();
        }

        private static void AddMapping(string ansi, string unicode)
        {
            if (!AnsiToUniMap.ContainsKey(ansi))
                AnsiToUniMap[ansi] = unicode;
            if (!UniToAnsiMap.ContainsKey(unicode))
                UniToAnsiMap[unicode] = ansi;
        }

        private static void InitMaps()
        {
            AddMapping("k¦", "শ্ব");
            AddMapping("kœ", "শ্ন");
            AddMapping("k¥", "শ্ম");
            AddMapping("kø", "শ্ল");
            AddMapping("°", "ক্ক");
            AddMapping("±", "ক্ট");
            AddMapping("²", "ক্ষ");
            AddMapping("³", "ক্ত");
            AddMapping("´", "ক্ম");
            AddMapping("µ", "ক্র");
            AddMapping("¶", "ক্ষ্ম");
            AddMapping("·", "খ্র");
            AddMapping("¸", "গ্ধ");
            AddMapping("¹", "গ্ন");
            AddMapping("º", "গ্ম");
            AddMapping("»", "গ্র");
            AddMapping("¼", "ঙ্ক");
            AddMapping("½", "ঙ্গ");
            AddMapping("¾", "ঙ্ক্ষ");
            AddMapping("¿", "ঙ্খ");
            AddMapping("À", "ঙ্ঘ");
            AddMapping("Á", "চ্চ");
            AddMapping("Â", "চ্ছ");
            AddMapping("Ã", "চ্ছ্ব");
            AddMapping("Ä", "চ্ঞ");
            AddMapping("Å", "জ্জ");
            AddMapping("Æ", "জ্ঝ");
            AddMapping("Ç", "জ্ঞ");
            AddMapping("È", "জ্ব");
            AddMapping("É", "জ্ঞ");
            AddMapping("Ê", "ঞ্চ");
            AddMapping("Ë", "ঞ্ছ");
            AddMapping("Ì", "ঞ্জ");
            AddMapping("Í", "ট্ফ");
            AddMapping("Î", "ট্ট");
            AddMapping("Ï", "ট্র");
            AddMapping("Ð", "ড্ড");
            AddMapping("Ñ", "ণ্ট");
            AddMapping("Ò", "ণ্ঠ");
            AddMapping("Ó", "ণ্ড");
            AddMapping("Ô", "ণ্ড্র");
            AddMapping("Õ", "ণ্ণ");
            AddMapping("Ö", "ন্ম");
            AddMapping("×", "ত্ম");
            AddMapping("Ø", "থ্ব");
            AddMapping("Ù", "দ্দ্ব");
            AddMapping("Ú", "দ্ব");
            AddMapping("Û", "ধ্ব");
            AddMapping("Ü", "ন্ট");
            AddMapping("Ý", "ন্ঠ");
            AddMapping("Þ", "ন্ড");
            AddMapping("ß", "ন্ত");
            AddMapping("à", "ন্ত্র");
            AddMapping("á", "ন্ত্ব");
            AddMapping("â", "ন্থ");
            AddMapping("ã", "ন্দ");
            AddMapping("ä", "ন্দ্ব");
            AddMapping("å", "ন্ধ");
            AddMapping("æ", "ন্ন");
            AddMapping("ç", "ন্ব");
            AddMapping("è", "ন্ম");
            AddMapping("é", "প্ট");
            AddMapping("ê", "প্স");
            AddMapping("ë", "প্ল");
            AddMapping("ì", "প্ত");
            AddMapping("í", "প্ন");
            AddMapping("î", "প্প");
            AddMapping("ï", "ফ্র");
            AddMapping("ð", "ব্দ");
            AddMapping("ñ", "ব্ধ");
            AddMapping("ò", "ব্ব");
            AddMapping("ó", "ব্ল");
            AddMapping("ô", "ভ্র");
            AddMapping("õ", "ম্ন");
            AddMapping("ö", "ম্প");
            AddMapping("÷", "ম্ফ");
            AddMapping("ø", "ম্ব");
            AddMapping("ù", "ম্ভ");
            AddMapping("ú", "ম্ম");
            AddMapping("û", "ম্ল");
            AddMapping("ü", "ল্ক");
            AddMapping("ý", "ল্গ");
            AddMapping("þ", "ল্ট");
            AddMapping("ÿ", "ল্প");

            AddMapping("¡", "ব্লি");
            AddMapping("¢", "স্ক");
            AddMapping("£", "স্খ");
            AddMapping("¤", "স্ট");
            AddMapping("¥", "স্ট্র");
            AddMapping("¦", "স্ত");
            AddMapping("§", "স্ত্র");
            AddMapping("¨", "্য");
            AddMapping("©", "র্");
            AddMapping("ª", "্র");
            AddMapping("«", "্র");
            AddMapping("¬", "স্থ");
            AddMapping("®", "ষ্ণ");
            AddMapping("¯", "ষ্ফ");
            AddMapping("°", "ক্ক");

            AddMapping("„", "ৃ");
            AddMapping("…", "ৃ");
            AddMapping("†", "ে");
            AddMapping("‡", "ে");
            AddMapping("ˆ", "ৈ");
            AddMapping("‰", "ৈ");
            AddMapping("Š", "ৗ");
            AddMapping("‹", "ৗ");

            AddMapping("A", "অ");
            AddMapping("Av", "আ");
            AddMapping("B", "ই");
            AddMapping("C", "ঈ");
            AddMapping("D", "উ");
            AddMapping("E", "ঊ");
            AddMapping("F", "ঋ");
            AddMapping("G", "এ");
            AddMapping("H", "ঐ");
            AddMapping("I", "ও");
            AddMapping("J", "ঔ");

            AddMapping("K", "ক");
            AddMapping("L", "খ");
            AddMapping("M", "গ");
            AddMapping("N", "ঘ");
            AddMapping("O", "ঙ");
            AddMapping("P", "চ");
            AddMapping("Q", "ছ");
            AddMapping("R", "জ");
            AddMapping("S", "ঝ");
            AddMapping("T", "ঞ");
            AddMapping("U", "ট");
            AddMapping("V", "ঠ");
            AddMapping("W", "ড");
            AddMapping("X", "ঢ");
            AddMapping("Y", "ণ");
            AddMapping("Z", "ত");
            AddMapping("_", "থ");
            AddMapping("`", "দ");
            AddMapping("a", "ধ");
            AddMapping("b", "ন");
            AddMapping("c", "প");
            AddMapping("d", "ফ");
            AddMapping("e", "ব");
            AddMapping("f", "ভ");
            AddMapping("g", "ম");
            AddMapping("h", "য");
            AddMapping("i", "র");
            AddMapping("j", "ল");
            AddMapping("k", "শ");
            AddMapping("l", "ষ");
            AddMapping("m", "স");
            AddMapping("n", "হ");
            AddMapping("o", "ড়");
            AddMapping("p", "ঢ়");
            AddMapping("q", "য়");
            AddMapping("r", "ৎ");
            AddMapping("s", "ং");
            AddMapping("t", "ঃ");
            AddMapping("u", "ঁ");

            AddMapping("v", "া");
            AddMapping("w", "ি");
            AddMapping("x", "ী");
            AddMapping("y", "ু");
            AddMapping("~", "ূ");
            AddMapping("&", "্");

            AddMapping("0", "০");
            AddMapping("1", "১");
            AddMapping("2", "২");
            AddMapping("3", "৩");
            AddMapping("4", "৪");
            AddMapping("5", "৫");
            AddMapping("6", "৬");
            AddMapping("7", "৭");
            AddMapping("8", "৮");
            AddMapping("9", "৯");
        }

        public static string AnsiToUnicode(string ansiText)
        {
            if (string.IsNullOrEmpty(ansiText)) return string.Empty;

            StringBuilder sb = new StringBuilder(ansiText);

            string pattern = @"([‡†])([^\s\da-zA-Z\<\>\;\|\&]+|[A-Za-z`_~][&][A-Za-z`_~]|[A-Za-z`_~])([vV])";
            string text = Regex.Replace(sb.ToString(), pattern, "$2ো");

            pattern = @"([‡†])([^\s\da-zA-Z\<\>\;\|\&]+|[A-Za-z`_~][&][A-Za-z`_~]|[A-Za-z`_~])([Š‹])";
            text = Regex.Replace(text, pattern, "$2ৌ");

            pattern = @"([w])([^\s\da-zA-Z\<\>\;\|\&]+|[A-Za-z`_~][&][A-Za-z`_~]|[A-Za-z`_~])";
            text = Regex.Replace(text, pattern, "$2ি");

            pattern = @"([‡†])([^\s\da-zA-Z\<\>\;\|\&]+|[A-Za-z`_~][&][A-Za-z`_~]|[A-Za-z`_~])";
            text = Regex.Replace(text, pattern, "$2ে");

            pattern = @"([‰ˆ])([^\s\da-zA-Z\<\>\;\|\&]+|[A-Za-z`_~][&][A-Za-z`_~]|[A-Za-z`_~])";
            text = Regex.Replace(text, pattern, "$2ৈ");

            pattern = @"([A-Za-z`_~]|[\u0980-\u09FF])(©)";
            text = Regex.Replace(text, pattern, "র্$1");

            var sortedKeys = new List<string>(AnsiToUniMap.Keys);
            sortedKeys.Sort((a, b) => b.Length.CompareTo(a.Length));

            foreach (var key in sortedKeys)
            {
                if (text.Contains(key))
                {
                    text = text.Replace(key, AnsiToUniMap[key]);
                }
            }

            return text;
        }

        public static string UnicodeToAnsi(string unicodeText)
        {
            if (string.IsNullOrEmpty(unicodeText)) return string.Empty;

            string text = unicodeText;

            text = Regex.Replace(text, @"([\u0985-\u09B9]|[\u09DC-\u09DF])(ো)", "†$1v");
            text = Regex.Replace(text, @"([\u0985-\u09B9]|[\u09DC-\u09DF])(ৌ)", "†$1Š");
            text = Regex.Replace(text, @"([\u0985-\u09B9]|[\u09DC-\u09DF])(ে)", "†$1");
            text = Regex.Replace(text, @"([\u0985-\u09B9]|[\u09DC-\u09DF])(ৈ)", "‰$1");
            text = Regex.Replace(text, @"([\u0985-\u09B9]|[\u09DC-\u09DF])(ি)", "w$1");

            text = Regex.Replace(text, @"র্([\u0985-\u09B9]|[\u09DC-\u09DF])", "$1©");

            var sortedKeys = new List<string>(UniToAnsiMap.Keys);
            sortedKeys.Sort((a, b) => b.Length.CompareTo(a.Length));

            foreach (var key in sortedKeys)
            {
                if (text.Contains(key))
                {
                    text = text.Replace(key, UniToAnsiMap[key]);
                }
            }

            return text;
        }
    }
}
