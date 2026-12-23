using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Game.Core.Saves.Json
{
    /// <summary>
    /// Writes a JsonValue tree to text. Pretty mode uses a 2-space indent, LF-only
    /// newlines, and no trailing newline. Arrays made entirely of scalars (Number,
    /// String, Bool, Null) print inline on one line — matching SPEC-save-load.md §4.6's
    /// canonical fixture for "recentTopicIds" and "dailyLikes" — while arrays containing
    /// Object/Array elements ("posts") print one child per line. See §13 discrepancy note.
    /// </summary>
    public static class JsonWriter
    {
        public static string Write(JsonValue root, bool pretty)
        {
            var sb = new StringBuilder();
            WriteValue(sb, root, pretty, 0);
            return sb.ToString();
        }

        private static void WriteValue(StringBuilder sb, JsonValue v, bool pretty, int indent)
        {
            switch (v.Kind)
            {
                case JsonKind.Null: sb.Append("null"); break;
                case JsonKind.Bool: sb.Append(v.RawBool ? "true" : "false"); break;
                case JsonKind.Number: WriteNumber(sb, v); break;
                case JsonKind.String: WriteString(sb, v.RawString); break;
                case JsonKind.Array: WriteArray(sb, v, pretty, indent); break;
                case JsonKind.Object: WriteObject(sb, v, pretty, indent); break;
            }
        }

        private static void WriteNumber(StringBuilder sb, JsonValue v)
        {
            if (v.IsIntegerNumber)
            {
                sb.Append(v.RawLong.ToString(CultureInfo.InvariantCulture));
                return;
            }

            double d = v.RawDouble;
            if (d == 0.0)
            {
                // ToString("R") is not guaranteed to distinguish -0.0 from 0.0 across
                // runtimes; check the bit pattern directly so Test 20's edge values round-trip.
                sb.Append(BitConverter.DoubleToInt64Bits(d) != 0 ? "-0" : "0");
                return;
            }
            sb.Append(d.ToString("R", CultureInfo.InvariantCulture));
        }

        private static void WriteString(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20)
                        {
                            sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            sb.Append(c);
                        }
                        break;
                }
            }
            sb.Append('"');
        }

        private static bool IsScalarArray(JsonValue arr)
        {
            foreach (JsonValue item in arr.Items)
            {
                if (item.Kind == JsonKind.Object || item.Kind == JsonKind.Array) return false;
            }
            return true;
        }

        private static void WriteArray(StringBuilder sb, JsonValue v, bool pretty, int indent)
        {
            IReadOnlyList<JsonValue> items = v.Items;
            if (items.Count == 0)
            {
                sb.Append("[]");
                return;
            }

            if (!pretty || IsScalarArray(v))
            {
                sb.Append('[');
                for (int i = 0; i < items.Count; i++)
                {
                    if (i > 0) sb.Append(pretty ? ", " : ",");
                    WriteValue(sb, items[i], pretty, indent);
                }
                sb.Append(']');
                return;
            }

            sb.Append('[');
            int childIndent = indent + 1;
            for (int i = 0; i < items.Count; i++)
            {
                sb.Append('\n');
                AppendIndent(sb, childIndent);
                WriteValue(sb, items[i], pretty, childIndent);
                if (i < items.Count - 1) sb.Append(',');
            }
            sb.Append('\n');
            AppendIndent(sb, indent);
            sb.Append(']');
        }

        private static void WriteObject(StringBuilder sb, JsonValue v, bool pretty, int indent)
        {
            IReadOnlyList<string> keys = v.Keys;
            if (keys.Count == 0)
            {
                sb.Append("{}");
                return;
            }

            if (!pretty)
            {
                sb.Append('{');
                for (int i = 0; i < keys.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    WriteString(sb, keys[i]);
                    sb.Append(':');
                    WriteValue(sb, v[keys[i]], pretty, indent);
                }
                sb.Append('}');
                return;
            }

            sb.Append('{');
            int childIndent = indent + 1;
            for (int i = 0; i < keys.Count; i++)
            {
                sb.Append('\n');
                AppendIndent(sb, childIndent);
                WriteString(sb, keys[i]);
                sb.Append(": ");
                WriteValue(sb, v[keys[i]], pretty, childIndent);
                if (i < keys.Count - 1) sb.Append(',');
            }
            sb.Append('\n');
            AppendIndent(sb, indent);
            sb.Append('}');
        }

        private static void AppendIndent(StringBuilder sb, int level)
        {
            for (int i = 0; i < level * 2; i++) sb.Append(' ');
        }
    }
}
