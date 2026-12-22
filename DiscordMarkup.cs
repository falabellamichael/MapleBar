using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace MapleBar;

// DeepSeek can emit the provider's tool envelope as ordinary streamed text.
// Only translate one complete Discord post. Never dispatch a raw tool name.
internal static class DiscordMarkup
{
    internal const string Marker="<｜DSML｜";
    const RegexOptions Options=RegexOptions.Singleline|RegexOptions.NonBacktracking|RegexOptions.CultureInvariant;
    static readonly Regex Invocation=new("""
        \A<｜DSML｜\s+(calls|function_calls)>\s*<｜DSML｜\s+invoke\s+name="discord">\s*(.*?)\s*</｜DSML｜\s+invoke>\s*</｜DSML｜\s+(calls|function_calls)>\z
        """,Options);
    static readonly Regex Parameter=new("""
        <｜DSML｜\s+parameter\s+name="([a-z_]+)"(?:\s+string="(?:true|false)")?>(.*?)</｜DSML｜\s+parameter>
        """,Options);
    const string Invalid="Maple couldn’t read that tool request. No local action ran. Check the destination before retrying.";

    internal static (string Text,Proposal? Action) Read(string input,int at,IReadOnlyList<ToolSpec> offered){
        var prefix=input[..at].TrimEnd();
        if(!offered.Any(t=>t.Name=="discord") || input.Length-at>12000 ||
            prefix.Contains("~~~")||prefix.Contains("```"))return (Invalid,null);
        string block=input[at..];
        // A Markdown copy may escape the structural lines as well as the message.
        if(block.StartsWith(Marker+" calls>\\\n",StringComparison.Ordinal)||
           block.StartsWith(Marker+" calls>\\\r\n",StringComparison.Ordinal)){
            block=block.Replace("\\\r\n","\n").Replace("\\\n","\n").Replace("\\</｜DSML｜","</｜DSML｜");
            block=Regex.Replace(block,@"\\([*_~\-])","$1",RegexOptions.NonBacktracking);
        }
        var match=Invocation.Match(block);
        if(!match.Success||match.Groups[1].Value!=match.Groups[3].Value)return (Invalid,null);
        var body=match.Groups[2].Value;
        if(body.Contains("<｜DSML｜ invoke")||body.Contains("~~~maple_tool"))return (Invalid,null);
        var args=new JsonObject();
        int offset=0;
        foreach(Match field in Parameter.Matches(body)){
            string key=field.Groups[1].Value,value=field.Groups[2].Value;
            if(!body.AsSpan(offset,field.Index-offset).IsWhiteSpace()||value.Contains("｜DSML｜")||
                args.ContainsKey(key)||args.Count>=4)return (Invalid,null);
            args[key]=value;
            offset=field.Index+field.Length;
        }
        if(!body.AsSpan(offset).IsWhiteSpace())return (Invalid,null);
        return Post(prefix,args);
    }

    internal static (string Text,Proposal? Action) Post(string prefix,JsonObject args){
        string? Value(string name)=>args[name] is JsonValue v&&v.TryGetValue<string>(out var s)?s:null;
        if(Value("action") is not ("send" or "send_message" or "send_message_named") ||
            args.Any(a=>a.Key is not ("action" or "channel_id" or "channel" or "guild" or "guild_id" or "content")) ||
            args.ContainsKey("channel_id")&&args.ContainsKey("channel") ||
            args.ContainsKey("guild_id")&&args.ContainsKey("guild"))return (Invalid,null);
        string? Target(string name){
            if(!args.TryGetPropertyValue(name+"_id",out var id))return Value(name)?.Trim();
            string? digits=id?.ToString().Trim();
            return digits!=null&&Regex.IsMatch(digits,@"\A[0-9]{10,22}\z")?digits:null;
        }
        string? channel=Target("channel"),guild=Target("guild"),content=Value("content")?.Trim();
        if(string.IsNullOrWhiteSpace(channel)||channel.Length>100||string.IsNullOrWhiteSpace(content)||
            (args.ContainsKey("guild_id")||args.ContainsKey("guild"))&&string.IsNullOrWhiteSpace(guild))
            return (Invalid,null);
        if(content.Length>1900)return ("The Discord post exceeds 1,900 characters. Shorten it before posting.",null);
        var clean=new JsonObject{["action"]="send",["channel"]=channel,["content"]=content};
        if(guild!=null)clean["guild"]=guild;
        return (prefix,new("discord",clean));
    }
}
