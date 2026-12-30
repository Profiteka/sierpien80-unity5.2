// Mały czytnik JSON dla plików treści (teksty i układ scen pozostają w plikach z wersji przeglądarkowej).
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Sierpien80
{
    /// <summary>Węzeł drzewa JSON z wygodnym dostępem.</summary>
    public sealed class J
    {
        public readonly Dictionary<string, J> Map;
        public readonly List<J> List;
        public readonly string Text;
        public readonly double Number;
        public readonly bool IsNumber;
        public readonly bool Flag;

        static readonly J Missing = new J();

        J()
        {
        }

        J(Dictionary<string, J> map)
        {
            Map = map;
        }

        J(List<J> list)
        {
            List = list;
        }

        J(string text)
        {
            Text = text;
        }

        J(double number)
        {
            Number = number;
            IsNumber = true;
        }

        J(bool flag)
        {
            Flag = flag;
        }

        public J this[string key]
        {
            get
            {
                J v;
                return Map != null && Map.TryGetValue(key, out v) ? v : Missing;
            }
        }

        public J this[int index]
        {
            get { return List != null && index >= 0 && index < List.Count ? List[index] : Missing; }
        }

        public bool Exists
        {
            get { return this != Missing; }
        }

        public int Count
        {
            get { return List != null ? List.Count : 0; }
        }

        public float F
        {
            get { return (float)Number; }
        }

        public int I
        {
            get { return (int)System.Math.Round(Number); }
        }

        public string S
        {
            get { return Text ?? ""; }
        }

        public float Or(float fallback)
        {
            return IsNumber ? (float)Number : fallback;
        }

        public static J Load(string resourcePath)
        {
            var asset = Resources.Load<TextAsset>(resourcePath);
            if (asset == null)
            {
                Debug.LogError("Sierpień 80: brak pliku treści " + resourcePath);
                return Missing;
            }
            int pos = 0;
            return Parse(asset.text, ref pos);
        }

        static void Skip(string s, ref int p)
        {
            while (p < s.Length && char.IsWhiteSpace(s[p]))
            {
                p++;
            }
        }

        static J Parse(string s, ref int p)
        {
            Skip(s, ref p);
            if (p >= s.Length)
            {
                return Missing;
            }
            char c = s[p];
            if (c == '{')
            {
                p++;
                var map = new Dictionary<string, J>();
                Skip(s, ref p);
                if (s[p] == '}')
                {
                    p++;
                    return new J(map);
                }
                while (p < s.Length)
                {
                    Skip(s, ref p);
                    string key = ParseString(s, ref p);
                    Skip(s, ref p);
                    p++;
                    map[key] = Parse(s, ref p);
                    Skip(s, ref p);
                    if (s[p] == ',')
                    {
                        p++;
                        continue;
                    }
                    p++;
                    break;
                }
                return new J(map);
            }
            if (c == '[')
            {
                p++;
                var list = new List<J>();
                Skip(s, ref p);
                if (s[p] == ']')
                {
                    p++;
                    return new J(list);
                }
                while (p < s.Length)
                {
                    list.Add(Parse(s, ref p));
                    Skip(s, ref p);
                    if (s[p] == ',')
                    {
                        p++;
                        continue;
                    }
                    p++;
                    break;
                }
                return new J(list);
            }
            if (c == '"')
            {
                return new J(ParseString(s, ref p));
            }
            if (s.Length - p >= 4 && string.CompareOrdinal(s, p, "true", 0, 4) == 0)
            {
                p += 4;
                return new J(true);
            }
            if (s.Length - p >= 5 && string.CompareOrdinal(s, p, "false", 0, 5) == 0)
            {
                p += 5;
                return new J(false);
            }
            if (s.Length - p >= 4 && string.CompareOrdinal(s, p, "null", 0, 4) == 0)
            {
                p += 4;
                return Missing;
            }
            int start = p;
            while (p < s.Length && (char.IsDigit(s[p]) || s[p] == '-' || s[p] == '+' || s[p] == '.' || s[p] == 'e' || s[p] == 'E'))
            {
                p++;
            }
            double number;
            double.TryParse(s.Substring(start, p - start), NumberStyles.Float, CultureInfo.InvariantCulture, out number);
            return new J(number);
        }

        static string ParseString(string s, ref int p)
        {
            var sb = new StringBuilder();
            p++;
            while (p < s.Length && s[p] != '"')
            {
                char c = s[p++];
                if (c == '\\' && p < s.Length)
                {
                    char e = s[p++];
                    switch (e)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 't': sb.Append('\t'); break;
                        case 'r': break;
                        case 'u':
                            sb.Append((char)int.Parse(s.Substring(p, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                            p += 4;
                            break;
                        default: sb.Append(e); break;
                    }
                }
                else
                {
                    sb.Append(c);
                }
            }
            p++;
            return sb.ToString();
        }
    }
}
