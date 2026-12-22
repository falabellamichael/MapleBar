using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MapleBar;

// A subcommand binds a real catalog entry and, for multiplexed tools, one
// operation. Both the composer and the form use the same argument validator.
internal sealed record SlashTool(string Path,ToolSpec Spec,string Hint,string Operation,string[] Fields,string[] Required)
{
    internal string Primary=>Required.FirstOrDefault()??Fields.FirstOrDefault()??"";
    internal bool Confirm=>Spec.Name switch{
        "discord"=>Operation=="send",
        "pc_gpu"=>Operation.StartsWith("set_"),
        "pc_window"=>Operation=="close",
        "pc_powershell"=>true,
        _=>!Spec.Local&&!Spec.ReadOnly
    };
    internal static IEnumerable<SlashTool> Expand(ToolSpec spec){
        SlashTool Op(string path,string op,string fields,string hint){
            var items=fields.Split(' ',StringSplitOptions.RemoveEmptyEntries);
            return new(path,spec,hint,op,items.Select(f=>f.TrimEnd('?')).ToArray(),items.Where(f=>!f.EndsWith('?')).ToArray());
        }
        switch(spec.Name){
            case "spotify_playback":
                foreach(var (verb,fields,hint) in new[]{
                    ("play","query type? device?","Play a song, search term or Spotify link"),
                    ("pause","device?","Pause the current track"),("resume","device?","Resume playback"),
                    ("next","device?","Skip to the next track"),("previous","device?","Return to the previous track"),
                    ("volume","level device?","Set volume from 0 to 100"),
                    ("seek","position relative? device?","Seek to a position such as 1:20"),
                    ("transfer","device","Move playback to a phone or PC"),
                    ("shuffle","enabled device?","Turn shuffle on or off"),("repeat","mode device?","Repeat off, context or track"),
                    ("speed","rate device?","Set playback speed, up to 2×"),
                    ("queue_add","query type? device?","Add a song or Spotify link to the queue"),
                    ("queue_move","queue_position destination_position device?","Move a queued track"),
                    ("queue_remove","queue_position device?","Remove a queued track")})
                    yield return Op("spotify "+verb.Replace('_','-'),verb,fields,hint);
                yield break;
            case "discord":
                foreach(string op in new[]{"status","servers","channels","read","send"})
                    yield return Op("discord "+op,op,op switch{"read"=>"channel limit? guild?","send"=>"channel content guild?","channels"=>"guild?",_=>""},
                        op switch{"send"=>"Review a post and its channel","read"=>"Read 1–20 messages",_=>"Discord bot "+op});
                yield break;
            case "pc_audio":
                foreach(string op in new[]{"status","volume","mute","unmute"})
                    yield return Op("audio "+op,op,op=="volume"?"level app?":"app?","Windows mixer · "+op+" for system or app");
                yield break;
            case "pc_window":
                foreach(string op in new[]{"list","focus","minimize","maximize","restore","close"})
                    yield return Op("window "+op,op,"app? pid?",op=="list"?"List windows, optionally filtered":"Choose a process name or PID");
                yield break;
            case "pc_ram":
                yield return Op("ram status","status","","Show installed RAM and configured speeds");
                yield return Op("ram open","open","","Open Ryzen Master");yield break;
            case "pc_gpu":
                yield return Op("gpu status","status","","Read clocks, limits and temperature");
                yield return Op("gpu benchmark","benchmark","","Run a short GPU-only Vulkan test");
                yield return Op("gpu last","last_benchmark","","Read the last saved GPU score");
                yield return Op("gpu compare","compare_benchmarks","","Compare previous GPU runs");
                foreach(var setting in Tuning.Settings)
                    foreach(var verb in new[]{"check","set"}){
                        bool reset=setting.Key=="reset";
                        var field=reset?"":setting.Unit=="MHz"?"mhz":"value";
                        var name=reset&&verb=="set"?"gpu reset":$"gpu {verb} {setting.Key}";
                        yield return Op(name,verb+"_"+setting.Key,field,setting.Title+" "+setting.Unit+" "+setting.Choices);
                    }
                yield break;
        }
        var path=spec.Name switch{
            "pc_file"=>"files open","pc_folder"=>"files list","pc_save"=>"files save",
            "pc_clipboard"=>"clipboard read","pc_copy"=>"clipboard write","pc_powershell"=>"pc powershell",
            "pc_notes"=>"notes list","pc_note"=>"notes new","pc_event"=>"calendar new",
            "spotify_now_playing"=>"spotify now","spotify_queue_list"=>"spotify queue",
            "weather_now"=>"web weather",
            "vivaldi_calendar_status"=>"calendar status","vivaldi_list_calendars"=>"calendar list",
            "vivaldi_list_events"=>"calendar events","vivaldi_search_events"=>"calendar search",
            "vivaldi_get_event"=>"calendar get","vivaldi_create_event"=>"calendar create",
            "vivaldi_update_event"=>"calendar update","vivaldi_delete_event"=>"calendar delete",
            _ when spec.Name.StartsWith("vivaldi_mail_")=>"mail "+spec.Name[13..].Replace('_','-'),
            _ when spec.Name.StartsWith("pc_")||spec.Name.StartsWith("spotify_")||spec.Name.StartsWith("web_")||
                spec.Name.StartsWith("vivaldi_")||spec.Name.StartsWith("mobile_")||spec.Name.StartsWith("edge_")
                =>spec.Name[..spec.Name.IndexOf('_')]+" "+spec.Name[(spec.Name.IndexOf('_')+1)..].Replace('_','-'),
            _=>"tools "+spec.Name
        };
        var schema=NemotronSession.Parameters(spec);
        var keys=spec.Fields.Split(',',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries);
        var required=(schema["required"] as JsonArray)?.Select(n=>n!.ToString()).ToArray()??[];
        yield return new(path,spec,spec.Summary,"",keys,required);
    }

    internal string TypeOf(string field)=>field switch{
        "relative" or "enabled" when Spec.Name=="spotify_playback"=>"boolean",
        "rate" when Spec.Name=="spotify_playback"=>"number",
        _=>NemotronSession.Parameters(Spec)["properties"]?[field]?["type"]?.ToString()??"string"
    };
    internal JsonObject InputArgs(string argument){
        var data=new JsonObject();
        if(string.IsNullOrWhiteSpace(argument)||Operation is "set_reset" or "check_reset"&&
            argument.Equals("factory",StringComparison.OrdinalIgnoreCase))return data;
        if(argument.StartsWith('{')&&Spec.Name!="pc_powershell"){
            try{
                return JsonNode.Parse(argument,null,new JsonDocumentOptions{AllowDuplicateProperties=false,MaxDepth=16}) as JsonObject
                    ??throw new PanelError("Supply a JSON object with named fields.");
            }catch(JsonException){throw new PanelError("Check the JSON fields, or use the argument form.");}
        }
        if(Primary=="")throw new PanelError("/"+Path+" takes no arguments.");
        if(Operation=="queue_move"){
            var parts=argument.Split(' ',StringSplitOptions.RemoveEmptyEntries);
            if(parts.Length!=2)throw new PanelError("Supply the current and destination positions.");
            data["queue_position"]=parts[0];data["destination_position"]=parts[1];
        }else if(Spec.Name=="discord"&&Operation is "read" or "send"){
            var parts=argument.Split(' ',2,StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries);
            data["channel"]=parts[0];
            if(parts.Length==2)data[Operation=="read"?"limit":"content"]=parts[1];
        }else if(Spec.Name=="pc_window"&&int.TryParse(argument,out _))data["pid"]=argument;
        else data[Primary]=argument;
        return data;
    }
    internal bool Incomplete(JsonObject args)=>Required.Any(f=>string.IsNullOrWhiteSpace(args[f]?.ToString()))||
        Spec.Name=="pc_window"&&Operation!="list"&&string.IsNullOrWhiteSpace(args["app"]?.ToString())&&args["pid"]==null;
    internal Proposal Bind(JsonObject input){
        var args=new JsonObject();
        if(Operation!="")args["action"]=Operation;
        if(Incomplete(input))throw new PanelError("Fill in the required fields.");
        foreach(var (key,node) in input){
            if(!Fields.Contains(key)||key is "__proto__" or "prototype" or "constructor"||node==null)
                throw new PanelError("Unknown or empty argument. Check the field names.");
            var value=node.ToString();
            if(string.IsNullOrWhiteSpace(value))continue;
            var rule=Spec.Schema?["properties"]?[key];
            JsonNode parsed=TypeOf(key) switch{
                "integer" when long.TryParse(value,NumberStyles.Integer,CultureInfo.InvariantCulture,out var n)=>JsonValue.Create(n),
                "boolean" when value.ToLowerInvariant() is "1" or "yes" or "on" or "true"=>JsonValue.Create(true),
                "boolean" when value.ToLowerInvariant() is "0" or "no" or "off" or "false"=>JsonValue.Create(false),
                "number" when double.TryParse(value,NumberStyles.Float,CultureInfo.InvariantCulture,out var d)&&double.IsFinite(d)=>JsonValue.Create(d),
                "array" or "object"=>Container(value,TypeOf(key)),
                "string" when node.GetValueKind()==JsonValueKind.String=>JsonValue.Create(value),
                _=>throw new PanelError("Expected "+TypeOf(key)+" for "+key+".")
            };
            if(rule?["enum"] is JsonArray allowed&&!allowed.Any(x=>JsonNode.DeepEquals(x,parsed)))
                throw new PanelError("Choose a listed value for "+key+".");
            if(parsed.GetValueKind()==JsonValueKind.Number){
                double number=double.Parse(parsed.ToString(),CultureInfo.InvariantCulture);
                if(number<(rule?["minimum"]?.GetValue<double>()??double.MinValue)||
                   number>(rule?["maximum"]?.GetValue<double>()??double.MaxValue))throw new PanelError(key+" is outside the allowed range.");
            }
            args[key]=parsed;
        }
        string Field(string k)=>args[k]?.ToString()??"";
        void Range(string field,int min,int max){
            if(args.ContainsKey(field)&&(!int.TryParse(Field(field),out int value)||value<min||value>max))
                throw new PanelError($"Use {min}–{max} for {field}.");
        }
        if(Spec.Name is "pc_audio" or "spotify_playback")Range("level",0,100);
        if(Spec.Name=="pc_window"){
            Range("pid",1,int.MaxValue);
            if(args.ContainsKey("app")&&args.ContainsKey("pid"))throw new PanelError("Choose an app or a PID.");
        }
        if(Spec.Name=="discord")Range("limit",1,20);
        if(Spec.Name.StartsWith("spotify_")){
            Range("limit",1,10);Range("queue_position",0,1000);Range("destination_position",0,1000);
            if(Field("type") is not ("" or "track" or "album" or "playlist" or "artist" or "episode" or "show"))
                throw new PanelError("Choose track, album, playlist, artist, episode or show.");
            if(Operation=="repeat"&&Field("mode") is not ("off" or "context" or "track"))
                throw new PanelError("Repeat accepts off, context or track.");
            if(Operation=="speed"&&args["rate"]!.GetValue<double>() is <=0 or >2)throw new PanelError("Use a speed above zero and up to 2.");
            if(Operation is "play" or "queue_add"&&(Field("query").StartsWith("spotify:")||Field("query").StartsWith("https://open.spotify.com/"))){
                args["uri"]=Field("query");args.Remove("query");
            }
        }
        if(Spec.Name=="pc_gpu"&&Tuning.IsSetting(Operation)&&!Operation.EndsWith("_reset")){
            var setting=Tuning.Settings.Single(x=>Operation.EndsWith("_"+x.Key));
            var value=Field(Primary).ToLowerInvariant();
            if(setting.Choices!=""&&!setting.Choices.Split(' ').Contains(value))throw new PanelError("Choose "+setting.Choices+".");
            if(setting.Unit!=""&&!int.TryParse(value,out _))throw new PanelError("Use a whole number for "+setting.Title+".");
        }
        return Tuning.NormalizeReset(new(Spec.Name,args));
    }
    static JsonNode Container(string value,string type){
        try{
            var json=JsonNode.Parse(value,null,new JsonDocumentOptions{AllowDuplicateProperties=false,MaxDepth=16});
            if(type=="array"&&json is JsonArray||type=="object"&&json is JsonObject)return json;
        }catch(JsonException){}
        throw new PanelError("Enter a JSON "+type+".");
    }
}
