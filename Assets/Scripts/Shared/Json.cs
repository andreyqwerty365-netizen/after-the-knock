using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AfterTheKnock
{
    // A small strict JSON codec: the domain remains independent of Unity and packages.
    public static class Json
    {
        public static object Parse(string source)
        {
            if (source == null || source.Length > 2000000) throw new FormatException("JSON size limit");
            var reader = new Reader(source);
            object value = reader.Value(0);
            reader.Space();
            if (!reader.End) throw new FormatException("Trailing JSON data");
            return value;
        }

        public static string Stringify(object value)
        {
            var result = new StringBuilder();
            Write(result, value, 0);
            return result.ToString();
        }

        private static void Write(StringBuilder output, object value, int depth)
        {
            if (depth > 64) throw new FormatException("JSON nesting limit");
            if (value == null) { output.Append("null"); return; }
            if (value is string) { Quote(output, (string)value); return; }
            if (value is bool) { output.Append((bool)value ? "true" : "false"); return; }
            var map = value as IDictionary;
            if (map != null)
            {
                output.Append('{'); bool first = true;
                foreach (DictionaryEntry entry in map)
                {
                    if (!(entry.Key is string)) throw new FormatException("JSON object key must be a string");
                    if (!first) output.Append(','); first = false;
                    Quote(output, (string)entry.Key); output.Append(':'); Write(output, entry.Value, depth + 1);
                }
                output.Append('}'); return;
            }
            var list = value as IEnumerable;
            if (list != null)
            {
                output.Append('['); bool first = true;
                foreach (var item in list) { if (!first) output.Append(','); first = false; Write(output, item, depth + 1); }
                output.Append(']'); return;
            }
            if (value is byte || value is short || value is int || value is long || value is uint || value is ulong || value is float || value is double || value is decimal)
            {
                double numeric = Convert.ToDouble(value, CultureInfo.InvariantCulture);
                if (Double.IsNaN(numeric) || Double.IsInfinity(numeric)) throw new FormatException("Non-finite JSON number");
                output.Append(Convert.ToString(value, CultureInfo.InvariantCulture)); return;
            }
            throw new FormatException("Unsupported JSON value: " + value.GetType().Name);
        }

        private static void Quote(StringBuilder output, string text)
        {
            output.Append('"');
            foreach (char c in text)
            {
                switch (c)
                {
                    case '"': output.Append("\\\""); break;
                    case '\\': output.Append("\\\\"); break;
                    case '\n': output.Append("\\n"); break;
                    case '\r': output.Append("\\r"); break;
                    case '\t': output.Append("\\t"); break;
                    case '\b': output.Append("\\b"); break;
                    case '\f': output.Append("\\f"); break;
                    default: if (c < 32) output.Append("\\u" + ((int)c).ToString("x4")); else output.Append(c); break;
                }
            }
            output.Append('"');
        }

        private sealed class Reader
        {
            private readonly string text;
            private int position;
            public Reader(string source) { text = source; }
            public bool End { get { return position >= text.Length; } }
            public void Space() { while (!End && Char.IsWhiteSpace(text[position])) position++; }
            private char Take() { if (End) throw new FormatException("Unexpected JSON end"); return text[position++]; }
            private void Require(char token) { Space(); if (Take() != token) throw new FormatException("Expected JSON token " + token); }
            public object Value(int depth)
            {
                if (depth > 64) throw new FormatException("JSON nesting limit");
                Space(); if (End) throw new FormatException("Missing JSON value");
                char c = text[position];
                if (c == '"') return String();
                if (c == '{')
                {
                    position++; var map = new Dictionary<string, object>(); Space();
                    if (!End && text[position] == '}') { position++; return map; }
                    while (true)
                    {
                        Space(); if (End || text[position] != '"') throw new FormatException("Missing object key");
                        string key = String(); Require(':');
                        if (map.ContainsKey(key)) throw new FormatException("Duplicate JSON key");
                        map.Add(key, Value(depth + 1)); Space(); char next = Take();
                        if (next == '}') return map;
                        if (next != ',') throw new FormatException("Missing object separator");
                    }
                }
                if (c == '[')
                {
                    position++; var list = new List<object>(); Space();
                    if (!End && text[position] == ']') { position++; return list; }
                    while (true)
                    {
                        list.Add(Value(depth + 1)); Space(); char next = Take();
                        if (next == ']') return list;
                        if (next != ',') throw new FormatException("Missing array separator");
                    }
                }
                if (c == 't') { Literal("true"); return true; }
                if (c == 'f') { Literal("false"); return false; }
                if (c == 'n') { Literal("null"); return null; }
                return Number();
            }

            private void Literal(string literal)
            {
                foreach (char expected in literal) if (Take() != expected) throw new FormatException("Invalid JSON literal");
            }

            private string String()
            {
                Require('"'); var result = new StringBuilder();
                while (true)
                {
                    char c = Take(); if (c == '"') return result.ToString();
                    if (c < 32) throw new FormatException("Control character in JSON string");
                    if (c != '\\') { result.Append(c); continue; }
                    switch (Take())
                    {
                        case '"': result.Append('"'); break;
                        case '\\': result.Append('\\'); break;
                        case '/': result.Append('/'); break;
                        case 'n': result.Append('\n'); break;
                        case 'r': result.Append('\r'); break;
                        case 't': result.Append('\t'); break;
                        case 'b': result.Append('\b'); break;
                        case 'f': result.Append('\f'); break;
                        case 'u':
                            if (position + 4 > text.Length) throw new FormatException("Incomplete Unicode escape");
                            int code;
                            if (!Int32.TryParse(text.Substring(position, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code)) throw new FormatException("Invalid Unicode escape");
                            result.Append((char)code); position += 4; break;
                        default: throw new FormatException("Invalid JSON escape");
                    }
                }
            }

            private object Number()
            {
                int start = position;
                if (!End && text[position] == '-') position++;
                if (End || text[position] < '0' || text[position] > '9') throw new FormatException("Invalid JSON number");
                if (text[position] == '0') position++;
                else while (!End && Char.IsDigit(text[position])) position++;
                bool fractional = false;
                if (!End && text[position] == '.') { fractional = true; position++; Digits(); }
                if (!End && (text[position] == 'e' || text[position] == 'E'))
                {
                    fractional = true; position++;
                    if (!End && (text[position] == '+' || text[position] == '-')) position++;
                    Digits();
                }
                string token = text.Substring(start, position - start);
                long integer;
                if (!fractional && Int64.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out integer)) return integer;
                double value;
                if (!Double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out value) || Double.IsInfinity(value) || Double.IsNaN(value)) throw new FormatException("Invalid JSON number");
                return value;
            }

            private void Digits()
            {
                int start = position; while (!End && Char.IsDigit(text[position])) position++;
                if (start == position) throw new FormatException("Missing JSON digits");
            }
        }
    }
}
