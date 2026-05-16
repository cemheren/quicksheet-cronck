using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace QuickSheetCronck;

class Program
{
    static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    static readonly string[] DayNames = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"];
    static readonly string[] DayAbbr = ["SUN", "MON", "TUE", "WED", "THU", "FRI", "SAT"];
    static readonly string[] MonthNames = ["-", "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"];
    static readonly string[] MonthAbbr = ["-", "JAN", "FEB", "MAR", "APR", "MAY", "JUN", "JUL", "AUG", "SEP", "OCT", "NOV", "DEC"];

    static void Main()
    {
        string? line;
        while ((line = Console.ReadLine()) != null)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            try
            {
                using var doc = JsonDocument.Parse(line);
                var root = doc.RootElement;
                string type = root.GetProperty("type").GetString() ?? "";

                if (type == "init")
                {
                    var resp = new { type = "register", name = "cronck", version = "1.0.0", prefix = "cronck" };
                    Console.WriteLine(JsonSerializer.Serialize(resp, JsonOpts));
                    Console.Out.Flush();
                }
                else if (type == "activate")
                {
                    string id = root.TryGetProperty("id", out var idProp) ? idProp.GetString() ?? "" : "";
                    string value = "";
                    int r = 0, c = 0;

                    // Read params array (QuickSheet sends the expression here, prefix-stripped)
                    if (root.TryGetProperty("params", out var paramsArr) && paramsArr.ValueKind == JsonValueKind.Array)
                    {
                        var arr = paramsArr.EnumerateArray();
                        if (arr.MoveNext()) value = arr.Current.GetString() ?? "";
                    }

                    // Read anchor for positioning
                    if (root.TryGetProperty("anchor", out var anchor))
                    {
                        string a = anchor.GetString() ?? "";
                        // Parse anchor like "A2" -> r=1, c=0
                        int ci = 0;
                        while (ci < a.Length && char.IsLetter(a[ci])) ci++;
                        if (ci > 0 && ci < a.Length)
                        {
                            string colPart = a[..ci].ToUpperInvariant();
                            c = 0;
                            foreach (char ch in colPart) c = c * 26 + (ch - 'A');
                            if (int.TryParse(a[ci..], out int rowNum)) r = rowNum - 1;
                        }
                    }

                    string result = ParseCron(value.Trim());

                    var resp = new
                    {
                        type = "write",
                        id,
                        cells = new[] { new { r, c = c + 1, v = result } }
                    };
                    Console.WriteLine(JsonSerializer.Serialize(resp, JsonOpts));
                    Console.Out.Flush();
                }
            }
            catch (Exception ex)
            {
                var err = new { type = "error", message = ex.Message };
                Console.WriteLine(JsonSerializer.Serialize(err, JsonOpts));
                Console.Out.Flush();
            }
        }
    }

    static string ParseCron(string expr)
    {
        if (string.IsNullOrWhiteSpace(expr))
            return "⚠ empty expression";

        string[] parts = expr.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 5 || parts.Length > 6)
            return $"⚠ expected 5 fields (min hr dom mon dow), got {parts.Length}";

        string joined = string.Join(" ", parts[..5]);
        if (joined == "* * * * *") return "Every minute";
        if (joined == "0 * * * *") return "Every hour, on the hour";
        if (joined == "0 0 * * *") return "Daily at midnight";
        if (joined == "0 0 * * 0") return "Weekly on Sunday at midnight";
        if (joined == "0 0 1 * *") return "Monthly on the 1st at midnight";
        if (joined == "0 0 1 1 *") return "Yearly on January 1st at midnight";

        string minute = parts[0];
        string hour = parts[1];
        string dom = parts[2];
        string month = parts[3];
        string dow = parts[4];

        var sb = new StringBuilder();
        sb.Append(DescribeTime(minute, hour));

        if (dom != "*")
        {
            sb.Append(", on day ");
            sb.Append(DescribeField(dom, null));
        }
        if (month != "*")
        {
            sb.Append(", in ");
            sb.Append(DescribeField(month, MonthNames));
        }
        if (dow != "*")
        {
            sb.Append(", on ");
            sb.Append(DescribeField(dow, DayNames));
        }

        return sb.ToString();
    }

    static string DescribeTime(string minute, string hour)
    {
        if (minute == "*" && hour == "*")
            return "Every minute";
        if (minute == "*")
            return $"Every minute during hour {DescribeField(hour, null)}";
        if (hour == "*")
        {
            if (minute.StartsWith("*/"))
                return $"Every {minute[2..]} minutes";
            return $"At minute {DescribeField(minute, null)} of every hour";
        }

        if (minute.StartsWith("*/"))
            return $"Every {minute[2..]} min during hour {DescribeField(hour, null)}";
        if (hour.StartsWith("*/"))
            return $"At :{Pad(minute)} every {hour[2..]} hours";

        if (int.TryParse(minute, out int m) && int.TryParse(hour, out int h))
            return $"At {h:D2}:{m:D2}";

        return $"At minute {DescribeField(minute, null)} of hour {DescribeField(hour, null)}";
    }

    static string DescribeField(string field, string[]? names)
    {
        if (field == "*") return "every";

        if (field.Contains('/'))
        {
            var sp = field.Split('/');
            if (sp[0] == "*")
                return $"every {sp[1]}";
            return $"{Resolve(sp[0], names)}-range every {sp[1]}";
        }

        if (field.Contains(','))
        {
            var items = field.Split(',').Select(f => Resolve(f.Trim(), names));
            return string.Join(", ", items);
        }

        if (field.Contains('-'))
        {
            var sp = field.Split('-');
            return $"{Resolve(sp[0], names)} through {Resolve(sp[1], names)}";
        }

        return Resolve(field, names);
    }

    static string Resolve(string val, string[]? names)
    {
        if (names != null && int.TryParse(val, out int idx) && idx >= 0 && idx < names.Length)
            return names[idx];
        string upper = val.ToUpperInvariant();
        for (int i = 0; i < DayAbbr.Length; i++)
            if (DayAbbr[i] == upper) return DayNames[i];
        for (int i = 1; i < MonthAbbr.Length; i++)
            if (MonthAbbr[i] == upper) return MonthNames[i];
        return val;
    }

    static string Pad(string v) => int.TryParse(v, out int n) ? n.ToString("D2") : v;
}
