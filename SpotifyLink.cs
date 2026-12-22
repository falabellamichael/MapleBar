using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MapleBar;

// Use OpenCode's installed Spotify MCP over a private stdio channel. The
// server already owns Connect login, device resolution and playback checks.
internal static class SpotifyLink
{
    static readonly string Server=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "opencode-spotify","server.mjs");
    static readonly string Node=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"nodejs","node.exe");
    static readonly string Cli=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Microsoft\WindowsApps\spotify_cli.exe");
    public static bool Installed=>File.Exists(Server)&&File.Exists(Node);
    public static readonly ToolSpec[] Tools=[
        new("spotify_now_playing","","Read the active Spotify item and playing or paused state.",true),
        new("spotify_devices","","List Spotify Connect players and active device.",true),
        new("spotify_search","query, type, limit","Search Spotify for a song, album, playlist, episode or artist. type defaults to track.",true),
        new("spotify_queue_list","","Read the Spotify queue.",true){ReadOnly=true},
        new("spotify_playback","action, query, type, uri, device, level, position, relative, enabled, mode, rate, queue_position, destination_position",
            "Spotify action play (query or exact URI), pause, resume, next, previous, transfer, volume (level 0-100, Windows app mixer on active local PC), seek, shuffle, repeat, speed, queue_add, queue_move or queue_remove. Omit device for active player or choose pc or phone.",true)
    ];
    public static async Task<string> Run(Proposal call,CancellationToken token)
    {
        if(!Tools.Any(t=>t.Name==call.Name))throw new PanelError("Unknown Spotify tool.");
        if(call.Name=="spotify_playback"&&call.Field("action")=="volume"&&File.Exists(Cli)){
            string? local=await LocalVolume(call,token);
            if(local!=null)return local;
        }
        if(!Installed)throw new PanelError("The local OpenCode Spotify connector or Node.js is missing.");
        var config=PcControl.Setup(Node,Server);
        config.WorkingDirectory=Path.GetDirectoryName(Server)!;
        token.ThrowIfCancellationRequested();
        using var child=Process.Start(config)??throw new PanelError("Could not open the Spotify connector.");
        using var cancel=token.Register(()=>PcControl.Stop(child));
        int sequence=0;
        async Task<JsonNode> Rpc(string method,object args){
            int id=++sequence;
            var line=JsonSerializer.Serialize(new {jsonrpc="2.0",id,method,@params=args});
            await child.StandardInput.WriteLineAsync(line.AsMemory(),token);
            while(await child.StandardOutput.ReadLineAsync(token) is string reply){
                if(reply.Length>2000000)throw new PanelError("Spotify response is too large.");
                var msg=JsonNode.Parse(reply);
                if(msg?["id"]?.ToString()!=id.ToString())continue;
                if(msg["result"] is JsonNode result)return result;
                break;
            }
            throw new PanelError("The Spotify connector could not complete this request.");
        }
        async Task<string> Tool(string name,JsonObject arguments){
            var result=await Rpc("tools/call",new {name,arguments});
            string value=result["content"]?[0]?["text"]?.ToString()??"";
            if(result["isError"]?.GetValue<bool>()==true)
                throw new PanelError(value.Length is >0 and <450?value:"Spotify rejected the arguments or could not confirm playback.");
            return value;
        }
        try{
            _=child.StandardError.BaseStream.CopyToAsync(Stream.Null);
            await Rpc("initialize",new {protocolVersion="2025-11-25",capabilities=new{},clientInfo=new{name="MapleBar",version="9"}});
            await child.StandardInput.WriteLineAsync("""{"jsonrpc":"2.0","method":"notifications/initialized"}""".AsMemory(),token);
            return await Dispatch(call,Tool);
        }finally{PcControl.Stop(child);}
    }
    // On this PC the Connect device and CLI both accepted volume writes
    // without moving the reported slider. Use the local app session only.
    static async Task<string?> LocalVolume(Proposal call,CancellationToken token){
        if(!int.TryParse(call.Field("level"),out int level)||level is <0 or >100)
            throw new PanelError("Choose a Spotify volume from 0 to 100.");
        string raw=await PcControl.Run(PcControl.Setup(Cli,"devices","list","--format","json"),null,token);
        var active=(JsonNode.Parse(raw)?["devices"] as JsonArray)?.SingleOrDefault(d=>d?["is_active"]?.GetValue<bool>()==true);
        string device=call.Field("device");
        if(active?["is_local"]?.GetValue<bool>()!=true||active["device_type"]?.ToString()!="computer"||
            (device!=""&&device!="pc"&&device!="desktop"&&device!=active["device_id"]?.ToString()))return null;
        token.ThrowIfCancellationRequested();
        var audio=Speaker.Mixer("Spotify",level);
        return JsonSerializer.Serialize(new{requested_level=level,actual_volume=audio.Level,mixer="Windows",muted=audio.Muted,verified_after_write=true});
    }
    internal static async Task<string> Dispatch(Proposal call,Func<string,JsonObject,Task<string>> tool){
        string name=call.Name["spotify_".Length..];
        var args=call.Args.DeepClone().AsObject();
        if(name!="playback")return await tool(name,args);
        string op=call.Field("action");
        if(op is "play" or "queue_add"&&call.Field("uri")==""&&call.Field("query").Trim() is { Length:>0 } query){
            string kind=call.Field("type") is {Length:>0} type?type:"track";
            string hits=await tool("search",new(){["query"]=query,["type"]=kind,["limit"]=1});
            if(JsonNode.Parse(hits) is not JsonArray {Count:>0} list||list[0]?["uri"]?.ToString() is not string uri||
               !uri.StartsWith("spotify:"+kind+":",StringComparison.Ordinal))
                throw new PanelError("Spotify found no matching item. Nothing played.");
            args["uri"]=uri;
        }
        args.Remove("query");args.Remove("type");
        if(op=="play"&&args["uri"]==null)args["action"]=op="resume";
        string output=await tool("playback",args);
        if(op is "play" or "pause" or "resume" or "previous" or "next" or "transfer" or "volume"){
            var data=JsonNode.Parse(output) as JsonObject;
            if(data?["verified"]?.GetValue<bool>()!=true&&data?["verified_after_write"]?.GetValue<bool>()!=true)
                throw new PanelError("Spotify did not confirm the change. Check playback before trying again.");
            // The connector accepts a difference of up to two volume points.
            // A player with coarse steps can still be at its original level.
            if(op=="volume"&&data["actual_volume"]?.ToString()!=call.Field("level")){
                string observed=data["actual_volume"]?.ToString() is string level?level+"%":"an unknown level";
                throw new PanelError($"Requested {call.Field("level")}%. Spotify reported {observed}. The player may round volume steps. No retry was sent.");
            }
        }
        if(string.IsNullOrWhiteSpace(output)||output.Trim()=="{}")return "Spotify accepted the command but did not return a verified state. Do not retry automatically.";
        return output;
    }
}
