using System.Globalization;
using System.Text;

namespace Game.Core.Saves.Json
{
    /// <summary>
    /// Strict recursive-descent JSON parser. Rejects trailing commas, comments,
    /// NaN/Infinity, unquoted keys, single quotes, and trailing non-whitespace after
    /// the root value. Never throws anything but SaveFormatException.
    /// </summary>
    public static class JsonParser
    {
        public static JsonValue Parse(string text)
        {
            if (text == null)
            {
                throw new SaveFormatException("Input text is null.");
            }

            var p = new Cursor(text);
            p.SkipWhitespace();
            JsonValue root = p.ParseValue();
            p.SkipWhitespace();
            if (!p.AtEnd)
            {
                throw p.Error("Trailing content after root value.");
            }
            return root;
        }

        private sealed class Cursor
        {
            private readonly string _s;
            private int _pos;
            private int _line = 1;
            private int _col = 1;

            public Cursor(string s)
            {
                _s = s;
                _pos = 0;
            }

            public bool AtEnd => _pos >= _s.Length;
            private char Current => _s[_pos];

            public SaveFormatException Error(string msg) => new SaveFormatException(msg, _line, _col);

            private void Advance()
            {
                if (_s[_pos] == '\n')
                {
                    _line++;
                    _col = 1;
                }
                else
                {
                    _col++;
                }
                _pos++;
            }

            public void SkipWhitespace()
            {
                while (!AtEnd)
                {
                    char c = Current;
                    if (c == ' ' || c == '\t' || c == '\n' || c == '\r')
                    {
                        Advance();
                    }
                    else
                    {
                        break;
                    }
                }
            }

            public JsonValue ParseValue()
            {
                if (AtEnd) throw Error("Unexpected end of input.");
                char c = Current;
                switch (c)
                {
                    case '{': return ParseObject();
                    case '[': return ParseArray();
                    case '"': return JsonValue.Str(ParseString());
                    case 't': ExpectLiteral("true"); return JsonValue.Bool(true);
                    case 'f': ExpectLiteral("false"); return JsonValue.Bool(false);
                    case 'n': ExpectLiteral("null"); return JsonValue.Null;
                    default:
                        if (c == '-' || (c >= '0' && c <= '9')) return ParseNumber();
                        throw Error($"Unexpected character '{c}'.");
                }
            }

            private void ExpectLiteral(string lit)
            {
                for (int i = 0; i < lit.Length; i++)
                {
                    if (AtEnd || Current != lit[i]) throw Error($"Invalid literal, expected '{lit}'.");
                    Advance();
                }
            }

            private JsonValue ParseObject()
            {
                Advance(); // consume '{'
                JsonValue obj = JsonValue.Object();
                SkipWhitespace();
                if (!AtEnd && Current == '}')
                {
                    Advance();
                    return obj;
                }

                while (true)
                {
                    SkipWhitespace();
                    if (AtEnd || Current != '"') throw Error("Expected a quoted string key.");
                    string key = ParseString();
                    SkipWhitespace();
                    if (AtEnd || Current != ':') throw Error("Expected ':' after object key.");
                    Advance();
                    SkipWhitespace();
                    JsonValue val = ParseValue();
                    obj[key] = val;
                    SkipWhitespace();
                    if (AtEnd) throw Error("Unexpected end of input inside object.");
                    if (Current == ',')
                    {
                        Advance();
                        SkipWhitespace();
                        if (!AtEnd && Current == '}') throw Error("Trailing comma in object.");
                        continue;
                    }
                    if (Current == '}')
                    {
                        Advance();
                        break;
                    }
                    throw Error("Expected ',' or '}' in object.");
                }
                return obj;
            }

            private JsonValue ParseArray()
            {
                Advance(); // consume '['
                JsonValue arr = JsonValue.Array();
                SkipWhitespace();
                if (!AtEnd && Current == ']')
                {
                    Advance();
                    return arr;
                }

                while (true)
                {
                    SkipWhitespace();
                    JsonValue val = ParseValue();
                    arr.Add(val);
                    SkipWhitespace();
                    if (AtEnd) throw Error("Unexpected end of input inside array.");
                    if (Current == ',')
                    {
                        Advance();
                        SkipWhitespace();
                        if (!AtEnd && Current == ']') throw Error("Trailing comma in array.");
                        continue;
                    }
                    if (Current == ']')
                    {
                        Advance();
                        break;
                    }
                    throw Error("Expected ',' or ']' in array.");
                }
                return arr;
            }

            private string ParseString()
            {
                Advance(); // consume opening quote
                var sb = new StringBuilder();
                while (true)
                {
                    if (AtEnd) throw Error("Unterminated string.");
                    char c = Current;
                    if (c == '"')
                    {
                        Advance();
                        break;
                    }
                    if (c == '\\')
                    {
                        Advance();
                        if (AtEnd) throw Error("Unterminated escape sequence.");
                        char esc = Current;
                        switch (esc)
                        {
                            case '"': sb.Append('"'); Advance(); break;
                            case '\\': sb.Append('\\'); Advance(); break;
                            case '/': sb.Append('/'); Advance(); break;
                            case 'b': sb.Append('\b'); Advance(); break;
                            case 'f': sb.Append('\f'); Advance(); break;
                            case 'n': sb.Append('\n'); Advance(); break;
                            case 'r': sb.Append('\r'); Advance(); break;
                            case 't': sb.Append('\t'); Advance(); break;
                            case 'u':
                                Advance();
                                sb.Append(ParseUnicodeEscape());
                                break;
                            default:
                                throw Error($"Invalid escape character '\\{esc}'.");
                        }
                    }
                    else if (c < 0x20)
                    {
                        throw Error("Unescaped control character in string.");
                    }
                    else
                    {
                        sb.Append(c);
                        Advance();
                    }
                }
                return sb.ToString();
            }

            private char ParseUnicodeEscape()
            {
                if (_pos + 4 > _s.Length) throw Error("Invalid \\u escape.");
                string hex = _s.Substring(_pos, 4);
                if (!ushort.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out ushort code))
                {
                    throw Error("Invalid \\u escape.");
                }
                for (int i = 0; i < 4; i++) Advance();
                return (char)code;
            }

            private static bool IsDigit(char c) => c >= '0' && c <= '9';

            private JsonValue ParseNumber()
            {
                int start = _pos;
                bool isFloat = false;

                if (!AtEnd && Current == '-') Advance();

                if (AtEnd || !IsDigit(Current)) throw Error("Invalid number literal.");
                if (Current == '0')
                {
                    Advance();
                }
                else
                {
                    while (!AtEnd && IsDigit(Current)) Advance();
                }

                if (!AtEnd && Current == '.')
                {
                    isFloat = true;
                    Advance();
                    if (AtEnd || !IsDigit(Current)) throw Error("Invalid number literal: expected digit after '.'.");
                    while (!AtEnd && IsDigit(Current)) Advance();
                }

                if (!AtEnd && (Current == 'e' || Current == 'E'))
                {
                    isFloat = true;
                    Advance();
                    if (!AtEnd && (Current == '+' || Current == '-')) Advance();
                    if (AtEnd || !IsDigit(Current)) throw Error("Invalid number literal: expected digit in exponent.");
                    while (!AtEnd && IsDigit(Current)) Advance();
                }

                string token = _s.Substring(start, _pos - start);

                // "-0" must round-trip as negative-zero (Test 20). long has no signed
                // zero, and empirically double.TryParse("-0", ...) does not reliably
                // preserve the sign bit on Unity's Mono runtime either — so the literal
                // token "-0" is special-cased directly to the IEEE-754 negative-zero
                // double rather than routed through either parser.
                if (!isFloat && token == "-0")
                {
                    return JsonValue.Num(-0.0);
                }

                if (!isFloat && long.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out long lval))
                {
                    return JsonValue.Int(lval);
                }

                if (!double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out double dval))
                {
                    throw Error("Invalid number literal.");
                }
                return JsonValue.Num(dval);
            }
        }
    }
}
