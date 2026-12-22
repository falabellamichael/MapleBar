using System.Net.Http;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace MapleBar;

internal static class CurrentWeather
{
    internal static readonly ToolSpec Spec=new("weather_now","city",
        "Read current outdoor temperature and conditions from Open-Meteo. Supply only the requested city, optionally followed by a comma and state or country. No addresses or private information.",true);
    static readonly HttpClient client=new(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){
        Timeout=TimeSpan.FromSeconds(15),MaxResponseContentBufferSize=256*1024
    };
    // The geocoder returns full province names even if the user or model
    // supplied the postal abbreviation. Never ignore an explicit qualifier.
    static readonly Dictionary<string,string> provinces=new(StringComparer.OrdinalIgnoreCase){
        ["AB"]="Alberta",["BC"]="British Columbia",["MB"]="Manitoba",["NB"]="New Brunswick",
        ["NL"]="Newfoundland and Labrador",["NS"]="Nova Scotia",["NT"]="Northwest Territories",
        ["NU"]="Nunavut",["ON"]="Ontario",["PE"]="Prince Edward Island",["QC"]="Quebec",
        ["SK"]="Saskatchewan",["YT"]="Yukon"
    };
    static bool Region(JsonObject place,string region){
        bool Is(string key,string value)=>string.Equals(place[key]?.ToString(),value,StringComparison.OrdinalIgnoreCase);
        return Is("admin1",region)||Is("country",region)||Is("country_code",region)||
            Is("country_code","CA")&&provinces.TryGetValue(region,out var full)&&Is("admin1",full);
    }
    // Show the source reading if the response skipped the temperature or
    // introduced a different one. Keep the estimate time visible in chat.
    internal static string CheckedReply(string reading,string reply){
        var lines=reading.Split('\n');
        var source=lines[0].Split(" at ");
        const string pattern=@"[-+]?\d+(?:\.\d+)?°[CF]";
        var actual=Regex.Matches(source[0],pattern).Select(m=>m.Value).ToArray();
        var known=Regex.Matches(reading,pattern).Select(m=>m.Value).ToHashSet();
        var reported=Regex.Matches(reply.Replace('−','-').Replace(" ",""),pattern);
        // Current conditions do not include a daily forecast. A repeated
        // number can still be wrong if apparent temperature is called a high.
        bool forecast=Regex.IsMatch(reply,@"\b(highs?|lows?|forecast|minimum|maximum|later|tonight|tomorrow|yesterday|sunny|snow\w*|cloud\w*|rain\w*)\b",
            RegexOptions.IgnoreCase|RegexOptions.CultureInvariant|RegexOptions.NonBacktracking);
        if(forecast||reported.Count==0||!actual.Contains(reported[0].Value)||reported.Any(m=>!known.Contains(m.Value)))
            reply=string.Join("\n",lines.SkipLast(1));
        var time=source.Length==2&&!reply.Contains(source[1])?source[1]+" · ":"";
        if(reply.Contains("open-meteo.com",StringComparison.OrdinalIgnoreCase)&&time=="")return reply;
        return reply.TrimEnd()+"\n\n"+time+"Open-Meteo · https://open-meteo.com/";
    }
    static async Task<JsonNode> Get(string url,CancellationToken token){
        var data=await client.GetStringAsync(url,token);
        return JsonNode.Parse(data)??throw new PanelError("Open-Meteo returned no weather data.");
    }
    internal static async Task<string> Read(string input,CancellationToken token){
        try{
            using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(TimeSpan.FromSeconds(22));
            return await Lookup(input,Get,DateTimeOffset.UtcNow,timeout.Token);
        }catch(OperationCanceledException)when(token.IsCancellationRequested){throw;}
        catch(Exception e)when(e is HttpRequestException or OperationCanceledException or System.Text.Json.JsonException or InvalidOperationException or FormatException or ArgumentOutOfRangeException){
            throw new PanelError("Current weather is unavailable from Open-Meteo. No temperature was verified.");
        }
    }
    internal static async Task<string> Lookup(string input,Func<string,CancellationToken,Task<JsonNode>> fetch,DateTimeOffset now,CancellationToken token){
        if(input.Length is <2 or >90||!Regex.IsMatch(input,@"\A[\p{L}\p{M} .,'’-]+\z",RegexOptions.NonBacktracking))
            throw new PanelError("Use just the city name and optional region or country.");
        var parts=input.Split(',',StringSplitOptions.TrimEntries);
        if(parts.Length==1){
            var province=provinces.Values.FirstOrDefault(p=>input.EndsWith(" "+p,StringComparison.OrdinalIgnoreCase));
            if(province!=null)parts=[input[..^(province.Length+1)].Trim(),province];
        }
        if(parts.Length>3||parts.Any(s=>s.Length<2))throw new PanelError("Use a city name, optionally followed by its region or country.");
        var places=await fetch("https://geocoding-api.open-meteo.com/v1/search?count=10&language=en&format=json&name="+Uri.EscapeDataString(parts[0]),token);
        var match=(places["results"] as JsonArray)?.OfType<JsonObject>().FirstOrDefault(place=>
            string.Equals(place["name"]?.ToString(),parts[0],StringComparison.OrdinalIgnoreCase)&&
            parts.Skip(1).All(region=>Region(place,region)));
        if(match==null||match["latitude"]==null||match["longitude"]==null)
            throw new PanelError("I couldn’t match that city. Try the full city and country name.");
        var lat=match["latitude"]!.GetValue<double>();var lon=match["longitude"]!.GetValue<double>();
        if(!double.IsFinite(lat)||!double.IsFinite(lon)||Math.Abs(lat)>90||Math.Abs(lon)>180)
            throw new PanelError("Invalid coordinates from Open-Meteo.");
        var url=FormattableString.Invariant($"https://api.open-meteo.com/v1/forecast?latitude={lat}&longitude={lon}&current=temperature_2m,apparent_temperature,relative_humidity_2m,wind_speed_10m&timezone=auto&timeformat=unixtime&forecast_days=1");
        var data=await fetch(url,token);
        if(data["current"] is not JsonObject current||current["temperature_2m"]==null||current["time"]==null||data["current_units"]?["temperature_2m"]?.ToString()!="°C")
            throw new PanelError("Open-Meteo returned no current temperature.");
        var time=DateTimeOffset.FromUnixTimeSeconds(current["time"]!.GetValue<long>());
        var temp=current["temperature_2m"]!.GetValue<double>();
        if(now-time>TimeSpan.FromMinutes(75)||time-now>TimeSpan.FromMinutes(20)||!double.IsFinite(temp)||temp is <-100 or >65)
            throw new PanelError("The weather reading was stale or invalid. No current temperature was verified.");
        var local=time.ToOffset(TimeSpan.FromSeconds(data["utc_offset_seconds"]?.GetValue<int>()??0));
        string location=string.Join(", ",new[]{"name","admin1","country"}.Select(k=>match[k]?.ToString()).Where(s=>!string.IsNullOrEmpty(s)).Distinct());
        var reading=FormattableString.Invariant($"{location} · {temp:0.#}°C ({temp*1.8+32:0.#}°F) at {local:yyyy-MM-dd HH:mm zzz}");
        foreach(var (key,label) in new[]{("apparent_temperature","Feels like"),("relative_humidity_2m","Humidity"),("wind_speed_10m","Wind")})
            if(current[key]!=null)reading+=$"\n{label} {current[key]}{data["current_units"]?[key]}";
        return reading+"\nOpen-Meteo current estimates · "+url;
    }
}
