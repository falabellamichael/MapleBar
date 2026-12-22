using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace MapleBar;

// Only recognize a complete, standalone control request in the user's own
// composer. Do not parse attachments, retrieved data or model output as commands.
internal static class DirectCommand
{
    static Match Match(string text,string pattern)=>Regex.Match(text,@"\A(?:"+pattern+@")\z",
        RegexOptions.IgnoreCase|RegexOptions.CultureInvariant|RegexOptions.NonBacktracking);
    static Proposal Op(string name,string action)=>new(name,new(){["action"]=action});
    public static Proposal? Parse(string input)
    {
        string s=input.Trim();
        if(s.StartsWith("/ps ",StringComparison.OrdinalIgnoreCase)&&s.Length>4)
            return new("pc_powershell",new(){["command"]=s[4..].Trim()});
        var post=Match(s,@"discord (?:send|post) (#[^\s]+) ([\s\S]+)");
        if(post.Success)return new("discord",new(){["action"]="send",["channel"]=post.Groups[1].Value,["content"]=post.Groups[2].Value});
        if(WebCommand(s) is Proposal web)return web;
        if(s.Length>300||s.IndexOfAny(['\r','\n'])>=0)return null;
        s=Regex.Replace(s.TrimEnd('?','!','.'),@"\s+"," ");
        s=Regex.Replace(s,@"^(?:(?:can|could|would) you )?(?:please )?","",RegexOptions.IgnoreCase);
        var bot=Match(s,@"(?:list |check |show )?discord (?:bot )?(status|channels|servers)");
        if(bot.Success)return Op("discord",bot.Groups[1].Value.ToLowerInvariant());
        var read=Match(s,@"discord read (#[^\s]+)(?: ([0-9]{1,2}))?");
        if(read.Success)return new("discord",new(){["action"]="read",["channel"]=read.Groups[1].Value,
            ["limit"]=read.Groups[2].Success?int.Parse(read.Groups[2].Value):10});
        if(Match(s,@"(?:open|launch|start) spotify").Success)return new("pc_launch",new(){["app"]="Spotify"});
        if(Match(s,@"(?:what(?:'s| is) playing(?: on spotify)?|spotify (?:status|now playing|what's playing)|now playing on spotify|what (?:song is playing|am i listening to)(?: on spotify)?)").Success)
            return new("spotify_now_playing",new());
        if(Match(s,@"(?:show |list |show my |list my )?spotify devices").Success)return new("spotify_devices",new());
        if(Match(s,@"(?:check |show |what is |what's )?spotify (?:volume|mixer)").Success)
            return new("pc_audio",new(){["action"]="status",["app"]="Spotify"});
        var mixer=Match(s,@"(?:set |change )?spotify mixer (?:to )?([0-9]{1,3})(?:%| percent)?");
        if(mixer.Success)return new("pc_audio",new(){["action"]="volume",["app"]="Spotify",["level"]=int.Parse(mixer.Groups[1].Value)});
        var playerMute=Match(s,@"(mute|unmute) spotify");
        if(playerMute.Success)return new("pc_audio",new(){["action"]=playerMute.Groups[1].Value.ToLowerInvariant(),["app"]="Spotify"});
        var music=Match(s,@"(?:spotify )?(pause|resume|play|skip|next|previous|go back)(?: (?:to the )?(?:song|track|music|playback|next song|next track|the song|the music))?(?: (?:on )?spotify)?");
        if(music.Success&&(s.Contains("spotify",StringComparison.OrdinalIgnoreCase)||s.Contains("music",StringComparison.OrdinalIgnoreCase)||
            s.Contains("song",StringComparison.OrdinalIgnoreCase)||s.Contains("track",StringComparison.OrdinalIgnoreCase))){
            string op=music.Groups[1].Value.ToLowerInvariant();
            return Op("spotify_playback",op switch{"skip"=>"next","go back"=>"previous","play"=>"resume",_=>op});
        }
        var named=Match(s,@"(?:play (.+) (?:on|in|using) spotify|spotify(?:,)? play (.+))");
        if(named.Success){
            string query=named.Groups[1].Success?named.Groups[1].Value:named.Groups[2].Value;
            if(query.Contains(" and then ",StringComparison.OrdinalIgnoreCase))return null;
            string field=query.StartsWith("spotify:")||query.StartsWith("https://open.spotify.com/")?"uri":"query";
            return new("spotify_playback",new(){["action"]="play",[field]=query});
        }
        var volume=Match(s,@"(?:set |change )?(?:my |the )?(spotify |system |windows |speaker |pc )?volume (?:to )?([0-9]{1,3})(?:%| percent)?(?: on (spotify))?");
        if(volume.Success){
            bool spotify=volume.Groups[1].Value.Trim().Equals("spotify",StringComparison.OrdinalIgnoreCase)||volume.Groups[3].Success;
            return new(spotify?"spotify_playback":"pc_audio",new(){["action"]="volume",["level"]=int.Parse(volume.Groups[2].Value)});
        }
        var mute=Match(s,@"(unmute|mute) (?:my |the )?(?:speakers|pc|audio|windows|computer|system)");
        if(mute.Success)return Op("pc_audio",mute.Groups[1].Value.ToLowerInvariant());
        if(Match(s,@"(?:show |check |what is |what's )?(?:my |the )?(?:system |speaker |windows |pc )?volume").Success)return Op("pc_audio","status");
        var gpu=Match(s,@"(check|set|change) (?:my |the )?(?:gpu )?(max(?:imum)?|min(?:imum)?) (?:gpu )?(?:core )?(?:clock|frequency|clock speed)(?: to)? ([0-9]{1,5}) ?mhz");
        if(gpu.Success&&s.Contains("gpu",StringComparison.OrdinalIgnoreCase)){
            string op=(gpu.Groups[1].Value.Equals("check",StringComparison.OrdinalIgnoreCase)?"check_":"set_")+gpu.Groups[2].Value[..3].ToLowerInvariant();
            return new("pc_gpu",new(){["action"]=op,["mhz"]=int.Parse(gpu.Groups[3].Value)});
        }
        // Maple's fixed workload measures GPU compute and memory only.
        if(Match(s,@"(?:run |start )?(?:a |the )?(?:quick |short |light )?(?:gpu |radeon |vram )benchmark|benchmark (?:my |the )?(?:gpu|pc|computer)|(?:run|start|do) (?:a |the )?(?:quick |short |light )?(?:pc|computer) benchmark(?: now)?").Success)
            return Op("pc_gpu","benchmark");
        if(Match(s,@"(?:compare (?:my |the )?(?:gpu|radeon) benchmarks?|(?:show |read )?(?:my |the )?(?:gpu|radeon) benchmark (?:history|comparison))").Success)
            return Op("pc_gpu","compare_benchmarks");
        if(Match(s,@"(?:show |read )?(?:my |the )?(?:last |latest )?(?:gpu |radeon )benchmark (?:results?|scores?|metrics|details)|(?:last|latest) gpu benchmark").Success)
            return Op("pc_gpu","last_benchmark");
        if(Match(s,@"(?:show |check |what is |what's |read )?(?:my |the )?gpu (?:status|clock|clocks|clock speed|frequency|limits|clock limits|temperature)").Success)
            return Op("pc_gpu","status");
        if(Match(s,@"(?:show |check |read )?(?:my |the )?(?:vram|gpu tuning|radeon tuning)(?: status| clock| timings?| settings)?").Success)return Op("pc_gpu","status");
        if(Match(s,@"(?:show |check |read )?(?:my |the )?(?:system )?(?:ram|memory)(?: status| speed| settings| configuration| modules)?").Success)return Op("pc_ram","status");
        if(Match(s,@"(?:open|launch) (?:amd )?ryzen master").Success)return Op("pc_ram","open");
        if(Tuning.Parse(s) is Proposal tuning)return tuning;
        if(Match(s,@"(?:list|show) (?:my |all )?(?:open )?windows").Success)return Op("pc_window","list");
        var window=Match(s,@"(focus|minimize|maximize|restore|close) ([a-z0-9_.-]+)");
        if(window.Success)return new("pc_window",new(){["action"]=window.Groups[1].Value.ToLowerInvariant(),["app"]=window.Groups[2].Value});
        return null;
    }
    internal static Proposal? WebCommand(string input){
        var search=Match(input,@"(?:web search|!search) (.+)");
        if(search.Success)return new("web_search",new(){["query"]=search.Groups[1].Value});
        var fetch=Match(input,@"(?:web fetch|!fetch) (\S+)");
        if(fetch.Success)return new("web_fetch",new(){["url"]=fetch.Groups[1].Value});
        return null;
    }
    public static string Describe(Proposal call,string result){
        if(call.Name=="pc_powershell")return "PowerShell finished. Open Tool details to see the local output.";
        if(!call.Name.StartsWith("spotify_"))return result;
        try{
            var json=JsonNode.Parse(result);
            if(call.Name=="spotify_devices"&&json is JsonArray devices)
                return devices.Count==0?"No Spotify Connect players found.":string.Join("\n",devices.Select(d=>
                    $"{d?["name"]} · {d?["device_type"]}"+(d?["is_active"]?.GetValue<bool>()==true?" · active":"")+
                    (d?["volume"]!=null?$" · Connect {d["volume"]}%":"")));
            if(call.Name=="spotify_now_playing"){
                if(json?["currently_playing"] is not JsonObject item)return "No current Spotify item.";
                return (item["is_playing"]?.GetValue<bool>()==true?"Playing":"Paused")+" · "+(item["description"]??item["uri"]);
            }
            if(json is JsonObject data&&data["verified_after_write"]?.GetValue<bool>()==true)
                return data["mixer"]?.ToString()=="Windows"?
                    $"Spotify · Windows mixer {data["actual_volume"]}%. "+(data["muted"]?.GetValue<bool>()==true?"Mixer is muted. ":"")+"Spotify’s own slider is separate.":
                    $"Spotify volume verified at {data["actual_volume"]}%.";
            if(json is JsonObject playback&&playback["verified"]?.GetValue<bool>()==true){
                string status=playback["is_playing"]?.GetValue<bool>()==false?"Paused":"Playing";
                return $"{status} · {playback["description"]??playback["uri"]}\nSpotify on {playback["device"]}";
            }
        }catch(Exception e)when(e is System.Text.Json.JsonException or InvalidOperationException){}
        return result;
    }
}
