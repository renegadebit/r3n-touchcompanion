// TouchCompanion - floating touchscreen buttons for Windows games
// Copyright (C) 2026 R3N
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Web.Script.Serialization;

namespace TouchCompanion
{
    // Ordered object so written files keep a readable, stable key order.
    internal sealed class JObj : List<KeyValuePair<string, object>>
    {
        internal void Add(string key, object value) { Add(new KeyValuePair<string, object>(key, value)); }
    }

    internal static class Json
    {
        internal static IDictionary<string, object> Parse(string text)
        {
            IDictionary<string, object> d = new JavaScriptSerializer().DeserializeObject(text) as IDictionary<string, object>;
            if (d == null) throw new FormatException("The file must contain one JSON object");
            return d;
        }

        internal static string Write(object value)
        {
            StringBuilder sb = new StringBuilder();
            Write(sb, value, 0);
            sb.Append("\r\n");
            return sb.ToString();
        }

        private static bool IsFlat(JObj o)
        {
            foreach (KeyValuePair<string, object> kv in o) if (kv.Value is IList) return false;
            return true;
        }

        private static void Write(StringBuilder sb, object v, int depth)
        {
            if (v == null) sb.Append("null");
            else if (v is string) Quote(sb, (string)v);
            else if (v is bool) sb.Append((bool)v ? "true" : "false");
            else if (v is int || v is long) sb.Append(Convert.ToInt64(v).ToString(CultureInfo.InvariantCulture));
            else if (v is double || v is float || v is decimal) sb.Append(Convert.ToDouble(v).ToString("0.####", CultureInfo.InvariantCulture));
            else if (v is JObj)
            {
                JObj o = (JObj)v;
                if (o.Count == 0) { sb.Append("{}"); return; }
                bool flat = IsFlat(o);
                sb.Append(flat ? "{ " : "{");
                for (int i = 0; i < o.Count; i++)
                {
                    if (i > 0) sb.Append(flat ? ", " : ",");
                    if (!flat) NewLine(sb, depth + 1);
                    Quote(sb, o[i].Key); sb.Append(": "); Write(sb, o[i].Value, depth + 1);
                }
                if (flat) sb.Append(" }"); else { NewLine(sb, depth); sb.Append("}"); }
            }
            else if (v is IList)
            {
                IList a = (IList)v;
                if (a.Count == 0) { sb.Append("[]"); return; }
                sb.Append("[");
                for (int i = 0; i < a.Count; i++)
                {
                    if (i > 0) sb.Append(",");
                    NewLine(sb, depth + 1); Write(sb, a[i], depth + 1);
                }
                NewLine(sb, depth); sb.Append("]");
            }
            else Quote(sb, Convert.ToString(v, CultureInfo.InvariantCulture));
        }

        private static void NewLine(StringBuilder sb, int depth) { sb.Append("\r\n").Append(' ', depth * 2); }

        private static void Quote(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4")); else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }
    }

    // Lenient, case-insensitive readers: a missing or wrong-typed value gives the default.
    internal static class JRead
    {
        internal static object Get(IDictionary<string, object> d, string key)
        {
            if (d == null) return null;
            foreach (KeyValuePair<string, object> kv in d)
                if (string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase)) return kv.Value;
            return null;
        }
        internal static string Str(IDictionary<string, object> d, string key, string def)
        {
            object o = Get(d, key);
            return o == null || o is IList || o is IDictionary<string, object> ? def : Convert.ToString(o, CultureInfo.InvariantCulture);
        }
        internal static double Num(IDictionary<string, object> d, string key, double def)
        {
            object o = Get(d, key);
            if (o == null || o is bool) return def;
            if (o is string)
            {
                double r;
                return double.TryParse((string)o, NumberStyles.Float, CultureInfo.InvariantCulture, out r) ? r : def;
            }
            try { return Convert.ToDouble(o, CultureInfo.InvariantCulture); } catch { return def; }
        }
        internal static bool Bool(IDictionary<string, object> d, string key, bool def)
        {
            object o = Get(d, key);
            if (o is bool) return (bool)o;
            bool r;
            return o is string && bool.TryParse((string)o, out r) ? r : def;
        }
        internal static IDictionary<string, object> Obj(IDictionary<string, object> d, string key) { return Get(d, key) as IDictionary<string, object>; }
        internal static IList List(IDictionary<string, object> d, string key) { return Get(d, key) as IList; }
    }
}
