namespace MapleBar;

internal sealed record SlashEntry(string Path,string Hint,string Section,SlashTool? Tool=null);

internal sealed class SlashCatalog
{
    static readonly (string Name,string Hint)[] Workspace=[
        ("goal","Set, pause or finish a goal for this chat"),
        ("editor","Open the local text and code editor"),
        ("help","Keyboard shortcuts, syntax and examples"),
        ("continue","Prepare the next step of the current goal"),
        ("chat","Return to this conversation"),
        ("new","Start a new chat after confirmation"),
        ("model","Choose a model for this provider"),
        ("provider","Switch between REACH, Codex, Devin and Cohere"),
        ("settings","Manage approvals and connected accounts"),
        ("refresh","Reload the tool catalog and models"),
        ("usage","See token counts, speed and timing"),
        ("history","Search messages in this conversation"),
        ("results","Browse completed tool results locally"),
        ("copy","Copy this conversation as text"),
        ("export","Copy this conversation as JSON"),
        ("status","Show the active provider, model and connections"),
        ("attach","Pick a file or inspect the current attachment"),
        ("detach","Remove the current attachment"),
        ("hardware","Open GPU, VRAM and system RAM controls")
    ];
    internal static readonly (string Name,string Hint)[] Groups=[
        ("spotify","Playback, volume, devices, search and queue"),
        ("pc","PC health, apps, shortcuts and PowerShell"),
        ("mail","Inbox, search, messages, drafts and labels"),
        ("calendar","Calendars, events and scheduling"),
        ("discord","Servers, channels, reading and posts"),
        ("web","Search the web or fetch a public page"),
        ("files","Choose, list and save local files"),
        ("notes","Recent notes and the note editor"),
        ("clipboard","Read or write clipboard text"),
        ("gpu","GPU status, benchmarks and Radeon settings"),
        ("ram","Memory modules and Ryzen Master"),
        ("window","List, focus and manage windows"),
        ("audio","Windows and per-app mixer controls"),
        ("vivaldi","Vivaldi tabs and pages"),
        ("edge","Edge tabs, pages and screenshots"),
        ("mobile","Phone tabs, pages and screenshots"),
        ("tools","Browse all connected actions")
    ];
    // These instructions become editable drafts. Only a separate Send shares text.
    internal static readonly Dictionary<string,string> Writing=new(){
        ["rewrite"]="Rewrite for clarity while keeping the original meaning and tone.",
        ["explain"]="Explain the selection step by step, defining unfamiliar terms.",
        ["summarize"]="Summarize the key points, decisions and open questions.",
        ["translate"]="Translate into the requested language, preserving formatting. Ask which language if unspecified.",
        ["review"]="Review for specific errors and risks, citing the relevant passages.",
        ["proofread"]="Fix spelling, grammar and punctuation with minimal changes.",
        ["simplify"]="Use plain language and shorter sentences without losing detail.",
        ["expand"]="Develop the main points with examples. Mark any assumptions.",
        ["shorten"]="Cut repetition and keep only essential details.",
        ["outline"]="Turn this into a hierarchical outline with headings.",
        ["brainstorm"]="Generate distinct ideas with a short rationale for each.",
        ["plan"]="Break this into ordered steps with dependencies and completion checks.",
        ["debug"]="Trace the likely cause, show a minimal fix and give a reproduction test.",
        ["refactor"]="Refactor the code for readability while preserving its public behavior.",
        ["tests"]="Write runnable regression tests for the code and its edge cases.",
        ["document"]="Write developer documentation with inputs, outputs, examples and limitations.",
        ["optimize"]="Identify bottlenecks and suggest measurable changes with tradeoffs.",
        ["convert"]="Convert the selection to the requested format. Ask if the target is missing.",
        ["compare"]="Compare the supplied alternatives using consistent criteria.",
        ["critique"]="Assess structure, evidence and tone, then suggest targeted improvements.",
        ["extract"]="Extract names, dates, decisions and action items as a table.",
        ["ask"]="Answer the question using the supplied context."
    };
    internal readonly List<SlashEntry> Roots=[];
    internal readonly List<SlashEntry> Actions=[];
    readonly Dictionary<string,SlashEntry> index=new(StringComparer.OrdinalIgnoreCase);
    internal SlashCatalog(IEnumerable<ToolSpec> catalog){
        void Root(string name,string hint,string group){
            var entry=new SlashEntry(name,hint,group);
            index.Add(name,entry);Roots.Add(entry);
        }
        foreach(var (name,hint) in Workspace.Take(3))Root(name,hint,"Workspace");
        foreach(var (name,hint) in Groups)Root(name,hint,"Tools");
        Root("weather","Current conditions for a city","Tools");
        Root("ps","Run a PowerShell command locally","Tools");
        foreach(var (name,hint) in Workspace.Skip(3))Root(name,hint,"Workspace");
        foreach(var (name,hint) in MapleDesk.EditorCommands)Root(name,hint,"Editor");
        foreach(var (name,hint) in Writing)Root(name,hint,"Assistant");
        foreach(var spec in catalog.DistinctBy(t=>t.Name)){
            foreach(var action in SlashTool.Expand(spec)){
                var entry=new SlashEntry(action.Path,action.Hint,"Tool",action);
                if(!index.TryAdd(action.Path,entry)){
                    // Keep a future provider's action accessible even on a label collision.
                    entry=entry with{Path="tools "+spec.Name};
                    if(!index.TryAdd(entry.Path,entry))continue;
                }
                Actions.Add(entry);
            }
        }
        foreach(var (name,description) in new[]{("start","Draft the first step"),("pause","Suspend the goal"),
            ("resume","Use the goal again"),("done","Mark the goal complete"),("clear","Remove the goal")}){
            var entry=new SlashEntry("goal "+name,description,"Goal");
            Actions.Add(entry);index.Add(entry.Path,entry);
        }
        if(index.TryGetValue("gpu reset",out var reset))index["gpu set reset"]=reset;
    }
    internal static bool Group(string name)=>Groups.Any(x=>x.Name.Equals(name,StringComparison.OrdinalIgnoreCase));
    internal SlashEntry? Resolve(string text,out string argument){
        string s=text.TrimStart().TrimStart('/').TrimStart();
        var parts=s.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries);
        argument="";
        if(parts.Length==0||!index.TryGetValue(parts[0],out var root))return null;
        var entry=root;
        int used=1;
        if(Group(root.Path)||root.Path=="goal"){
            for(int n=Math.Min(3,parts.Length);n>=2;n--){
                if(!index.TryGetValue(string.Join(' ',parts,0,n),out var exact))continue;
                entry=exact;used=n;break;
            }
        }
        for(int i=0;i<used;i++){
            s=s[parts[i].Length..];
            // One separator belongs to the command. Further spaces, tabs and
            // line breaks may be part of the user's edit.
            if(entry.Section=="Editor"&&s.Length>0){
                argument=s[1..];return entry;
            }
            s=s.TrimStart();
        }
        argument=s.TrimEnd();
        return entry;
    }
    internal IEnumerable<SlashEntry> Search(string query){
        string s=query.TrimStart().TrimStart('/').Trim();
        string[] words=s.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries);
        string first=words.FirstOrDefault()?.ToLowerInvariant()??"";
        bool all=first=="tools",nested=Group(first)||first=="goal"&&query.TrimStart().Contains(' ');
        var entries=nested?Actions.Where(e=>all?e.Tool!=null:e.Path.StartsWith(first+" ")):s.Length==0?Roots:Roots.Concat(Actions);
        var keys=nested?words.Skip(1).ToArray():words;
        bool Has(string v,string key)=>v.Contains(key,StringComparison.OrdinalIgnoreCase);
        return entries.Where(e=>keys.All(k=>Has(e.Path,k)||Has(e.Hint,k)||Has(e.Tool?.Spec.Name??"",k)))
            .OrderBy(e=>e.Path.Equals(s,StringComparison.OrdinalIgnoreCase)?0:
                e.Path.StartsWith(s,StringComparison.OrdinalIgnoreCase)?1:keys.All(k=>Has(e.Path,k))?2:3);
    }
}
