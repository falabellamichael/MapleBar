using System.Text.RegularExpressions;

namespace MapleBar;

// One decision per user request. This guard can reject a reply, never produce
// executable arguments from prose. Only the existing proposal parsers do that.
internal sealed class ToolTurn
{
    const RegexOptions Options=RegexOptions.IgnoreCase|RegexOptions.CultureInvariant|RegexOptions.NonBacktracking;
    internal string? Named {get;}
    internal string? Focus {get;}
    internal bool SingleStep {get;}
    internal string? ListRead {get;}
    internal bool NeedsCall {get;}
    internal const string Instruction="This is an action request. Your first step must be one actual tool request. If a detail is missing, ask a short question. If unsupported or unsafe, state the limitation. Never announce progress or completion in place of a call.";
    internal ToolTurn(string? prompt,ToolSpec[] tools){
        if(string.IsNullOrWhiteSpace(prompt)||prompt.Length>2000||prompt.IndexOfAny(['\r','\n'])>=0)return;
        var s=Regex.Replace(prompt.Trim(),@"\s+"," ");
        s=Regex.Replace(s,@"^(?:(?:hi|hey|hello)(?: maple)?[,! ]+)?(?:(?:can|could|will|would) you )?(?:please )?","",Options);
        if(Regex.IsMatch(s,@"^(?:why|explain|describe|teach|say|quote|translate|write|pretend|simulate|imagine|if|do not|don['’]t|never)\b|\b(?:how to|how (?:can|do) i|without (?:running|using|executing)|as an example)\b",Options))return;
        var named=Regex.Match(s,@"^(?:use|run|call|invoke|execute) (?:the )?(?<name>[a-z][a-z0-9_]+)\b",Options);
        if(named.Success)Named=tools.FirstOrDefault(t=>t.Name.Equals(named.Groups["name"].Value,StringComparison.OrdinalIgnoreCase))?.Name;
        // Require evidence for operational requests regardless of which tool
        // the model chooses. Ordinary conversation and writing stay free-form.
        var read=NemotronSession.RequiredRead(prompt,out _);
        NeedsCall=Named!=null||read!=null||Regex.IsMatch(s,@"^(?:list|show|check) (?:my |the |all )?",Options)&&
            tools.Any(t=>t.ReadOnly&&t.Name.Split('_').Where(x=>x!="list").All(x=>s.Contains(x,StringComparison.OrdinalIgnoreCase)))||Regex.IsMatch(s,
            @"^(?:(?:run|execute|launch|start|open|close|minimize|maximize|mute|unmute|pause|resume|play|skip|benchmark|restart|reboot|download|upload|install|uninstall|schedule|reschedule|archive|unarchive|forward|delete|rename|move|save|paste|fetch|retrieve|sync|refresh|look up|search|browse|navigate to|switch to|go to|turn on|turn off|shut down)\b"+
            @"|(?:send|post|publish|reply|copy|mark|flag|unflag|create|add|set|update|change|clear|remove|edit|cancel|pin|unpin|restore|check|read|scan|inspect|review|list|show|get|find|summari[sz]e)\b.{0,64}\b(?:currently|current|latest|today|now|live|desktop|windows|clipboard|browser|tabs?|bookmarks?|spotify|discord|vivaldi|calendar|meetings?|events?|inbox|mailbox|e-?mails?|folders?|files?|volume|gpu|cpu|ram|pc)\b"+
            @"|(?:what['’]s|what is|which|how many|when is|what are)\b.{0,64}\b(?:my|currently|latest|today|now|live)\b.{0,40}\b(?:calendar|meetings?|events?|e-?mails?|inbox|tabs?|playlist|queue|apps|windows|desktop|pc|gpu|cpu|ram)\b)",Options);
        if(!NeedsCall)return;
        bool simple=s.Length<=130&&!Regex.IsMatch(s,@"\b(?:and|then|before|after|also|or|except|using|without)\b|[;,&]",Options);
        Focus=Named??tools.FirstOrDefault(t=>t.Name==read)?.Name;
        if(Focus==null&&simple)Focus=BestMatch(s,tools);
        SingleStep=Focus!=null&&simple&&Named==null;
        // For an exact listing request the user has already supplied both
        // the service and the resource. Never infer arguments or writes.
        if(!SingleStep||!Regex.IsMatch(s,@"^(?:list|show|check) [a-z0-9 ]+[?!.]?$",Options))return;
        var spec=tools.First(t=>t.Name==Focus);
        if(!spec.ReadOnly||spec.Fields.Length>0||!spec.Name.Split('_').Contains("list"))return;
        var words=s.TrimEnd('?','!','.').ToLowerInvariant().Split(' ').Skip(1)
            .Except(["my","the","all","open","browser","current","me"]).ToHashSet();
        if(words.Count>=2&&words.SetEquals(spec.Name.Split('_').Where(x=>x!="list")))ListRead=spec.Name;
    }
    // Only narrow a short request with a distinctive term and a unique
    // best match. Keep the full catalog for ties and compound work.
    static string? BestMatch(string s,ToolSpec[] tools){
        static HashSet<string> Words(string text)=>Regex.Matches(text.ToLowerInvariant(),@"[a-z0-9]{3,}")
            .Select(m=>m.Value).ToHashSet();
        var terms=Words(s);
        terms.ExceptWith(["the","this","that","and","you","for","please","run","start","use","get","list","open",
            "check","show","read","find","look","now","current","latest","all","from","with","into","quick","only","browser"]);
        if(terms.Count==0)return null;
        var index=tools.Select(t=>(t.Name,names:Words(t.Name),words:Words(t.Name+" "+t.Summary))).ToArray();
        var distinct=terms.Where(term=>index.Count(t=>t.words.Contains(term)) is >=1 and <=6).ToArray();
        if(distinct.Length==0)return null;
        var top=index.Where(t=>distinct.Any(t.words.Contains))
            .Select(t=>(t.Name,score:terms.Count(t.words.Contains)+2*terms.Count(t.names.Contains)))
            .OrderByDescending(t=>t.score).Take(2).ToArray();
        return top.Length==1||top[0].score>top[1].score?top[0].Name:null;
    }
    internal static bool PromiseOnly(string text){
        if(text.Length>280)return false;
        return Regex.IsMatch(text.Trim(),
            @"^(?:(?:sure(?: thing)?|absolutely|ok(?:ay)?|certainly|of course|alright|yes|on it)[\s!.,:—-]+)?"+
            @"(?:(?:(?:let me|i['’]ll|i will|i['’]m going to) (?:just |quickly |now )?(?:check|look|review|read|fetch|pull|find|search|run|open|scan|inspect|summari[sz]e|retrieve|get|take a look)\b|(?:i['’]m )?(?:checking|reviewing|fetching|pulling|searching|scanning|looking up|running)\b)[^.!?:\r\n]*|(?:one moment|give me a moment|please wait))[\s.!…]*$",Options);
    }
    // A missed action does not become valid by rewording its progress notice.
    // For action turns allow only a clarification or a clear limitation.
    internal bool MissingCall(string reply,bool hasResult){
        if(PromiseOnly(reply))return true;
        var s=reply.Trim().TrimStart('*','#',' ');
        if(hasResult)return Regex.IsMatch(s,@"^.{1,60}\b(?:in progress|underway|coming up|running\.\.|running…)\s*(?:[.!…—-]|$)",Options);
        if(Regex.IsMatch(s,@"^(?:(?:done|completed|finished|sent|saved|successfully|all set|on it)\b|(?:i['’]ve|i have|i) (?:just )?(?:ran|started|opened|sent|saved|created|deleted|scheduled|updated|launched|moved|changed|posted|executed|copied)\b|.{1,60}\b(?:is |has been )?(?:in progress|underway|coming up|successfully completed|successfully sent|running)\s*[!…—-]|\b.{1,50} running\.\.)",Options))return true;
        if(!NeedsCall)return false;
        var question=s.EndsWith('?')&&s.Length<=500&&Regex.IsMatch(s,@"^(?:which|what|who|when|where|could|would|can|do|did|should|is|are|please)\b",Options);
        return !question&&!Regex.IsMatch(s,@"^(?:sorry[,.! ]+)?(?:i |maple |i['’]m |i am |this (?:tool|action) is )?(?:cannot|can['’]t|couldn['’]t|could not|unable to|not available|unavailable|unsupported|not supported|not connected|no access|don['’]t have|do not have|not allowed|not permitted|won['’]t|need (?:more|your|the)|please (?:provide|specify|confirm|choose|select|connect|sign in))\b",Options);
    }
}
