using System;
using System.Collections.Generic;
using System.Globalization;

namespace AfterTheKnock
{
    public static class D
    {
        public static Dictionary<string, object> Map(object value) { return value as Dictionary<string, object> ?? new Dictionary<string, object>(); }
        public static List<object> List(object value) { return value as List<object> ?? new List<object>(); }
        public static object Get(Dictionary<string, object> map, string key, object fallback = null) { object value; return map != null && map.TryGetValue(key, out value) ? value : fallback; }
        public static string S(Dictionary<string, object> map, string key, string fallback = "") { return Get(map, key) as string ?? fallback; }
        public static int I(Dictionary<string, object> map, string key, int fallback = 0) { try { var value = Get(map, key); return value == null ? fallback : Convert.ToInt32(value, CultureInfo.InvariantCulture); } catch { return fallback; } }
        public static double F(Dictionary<string, object> map, string key, double fallback = 0) { try { var value = Get(map, key); return value == null ? fallback : Convert.ToDouble(value, CultureInfo.InvariantCulture); } catch { return fallback; } }
        public static bool B(Dictionary<string, object> map, string key, bool fallback = false) { object value = Get(map, key); return value is bool ? (bool)value : fallback; }
        public static Dictionary<string, object> Clone(Dictionary<string, object> map) { return Map(Json.Parse(Json.Stringify(map))); }
    }
}
