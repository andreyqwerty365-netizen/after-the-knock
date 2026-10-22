using System;
using System.Collections.Generic;
using AfterTheKnock;

public static class JsonTests {
    public static int Main() {
        try {
            var map = (Dictionary<string,object>)Json.Parse("{\"text\":\"После стука\\n\\u0412\",\"values\":[true,null,2.5,-3e2]}");
            if ((string)map["text"] != "После стука\nВ") throw new Exception("Cyrillic and JSON escapes must survive");
            var values = (List<object>)map["values"];
            if (values.Count != 4 || Convert.ToDouble(values[3]) != -300) throw new Exception("JSON numbers and arrays");
            var restored = (Dictionary<string,object>)Json.Parse(Json.Stringify(map));
            if ((string)restored["text"] != (string)map["text"]) throw new Exception("Roundtrip must preserve text");
            bool rejected = false;
            try { Json.Parse("{\"x\":1}garbage"); } catch (FormatException) { rejected = true; }
            if (!rejected) throw new Exception("Trailing data must be rejected");
            rejected = false;
            try { Json.Parse("{\"x\":NaN}"); } catch (FormatException) { rejected = true; }
            if (!rejected) throw new Exception("Non-finite JSON must be rejected");
            Console.WriteLine("PASS: JSON Cyrillic, escapes, arrays, numbers, roundtrip and malformed input");
            return 0;
        } catch (Exception e) { Console.WriteLine("FAIL: " + e.Message); return 1; }
    }
}
