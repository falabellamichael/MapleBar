using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using static MapleBar.MapleControls;
using static MapleBar.Ui;

namespace MapleBar;

internal sealed partial class MapleDesk
{
    // Only a user gesture in the composer or command palette reaches this dispatcher.
    // Prefix matches are navigation, never permission to run an action.
    void DispatchCommand(TextBox source,string? command=null,bool browse=false){
        if(running!=null||dialog||preview)return;
        if(Thread.Pending!=null){Home();State("Review action",true);return;}
        string raw=(command??source.Text).TrimStart();
        var entry=Commands.Resolve(raw,out string arg);
        if(entry==null||SlashCatalog.Group(entry.Path)){
            if(slashBox==null)ShowCommands(source);
            if(entry==null&&matches.Length==1)FillCommand("/"+matches[0].Path+" ");
            else if(slashBox!=null)slashBox.Focus();
            return;
        }
        string name=entry.Path;
        if(name is "ps" or "weather")
            entry=Commands.Resolve(name=="ps"?"pc powershell":"web weather",out _)!;
        CloseCommands();
        try{
            if(entry.Tool is {} action){
                var values=action.InputArgs(arg);
                if(browse||action.Incomplete(values)){
                    if(values.Any(x=>!action.Fields.Contains(x.Key)))throw new PanelError("Unknown field. Choose an argument from the form.");
                    ToolForm(action,values,source==input);
                }else{
                    var request=action.Bind(values);
                    if(source==input)input.Clear();
                    InvokeCommand(action,request);
                }
                return;
            }
            if(source==input)input.Clear();
            switch(entry.Section){
                case "Editor":RunEditorCommand(name,arg);return;
                case "Goal":GoalCommand(name[5..],arg);return;
                case "Assistant":WritingPage(name,arg);return;
            }
            switch(name){
                case "editor":OpenEditor();break;
                case "goal":GoalCommand("",arg);break;
                case "continue":GoalCommand("start",arg);break;
                case "help":CommandHelp();break;
                case "chat":Home();break;
                case "new":{
                    var page=PageView("New chat");
                    page.Children.Add(Copy("Clear the current "+active+" chat, its draft, goal and editor? Your saved files stay on disk.",p.Text));
                    page.Children.Add(Tap(p,"Clear and start",NewChat,true));
                    ContentView(Scroll(page),true);break;
                }
                case "provider":
                    if(Enum.TryParse<Provider>(arg,true,out var target)&&target.ToString().Equals(arg,StringComparison.OrdinalIgnoreCase))
                        SelectProvider(target);
                    else ListPage("Provider",Enum.GetValues<Provider>().Select<Provider,(string,string,Action)>(key=>
                        (key.ToString(),key==active?"Current provider":"Switch to this chat",()=>SelectProvider(key))));
                    break;
                case "model":Models();break;
                case "settings":Connections();break;
                case "refresh":Home();LoadModels(true);break;
                case "usage":Usage();break;
                case "history":case "results":BrowseHistory(name=="results",arg);break;
                case "copy":case "export":
                    Home();if(Thread.Messages.Count==0)State("Empty chat");else CopyThread(name=="export");break;
                case "status":{
                    var page=PageView("Workspace status");
                    page.Children.Add(Copy($"{active} · {ModelLabel(Model)}\n{Commands.Roots.Count} commands · {Commands.Actions.Count(x=>x.Tool!=null)} actions\n"+
                        $"{available.Count(t=>!t.Local)} bridge tools · "+(prefs.YoloMode?"YOLO on":"Review on")+
                        "\n"+(Thread.Attachment==""?"No attachment":Thread.Label+" attached"),p.Text,14));
                    page.Children.Add(Tap(p,"Settings",Connections));
                    ContentView(Scroll(page),true);break;
                }
                case "attach":
                    if(Thread.Attachment!="")Preview(Thread.Label,Thread.Attachment,Thread.AttachedTrace);
                    else Perform(new("pc_file",new()));
                    break;
                case "detach":Detach();Home();break;
                case "hardware":Hardware();break;
                default:throw new PanelError("This command is unavailable.");
            }
        }catch(Exception ex){
            if(source==input&&input.Text.Length==0)input.Text=raw;
            Error(MapleLink.Problem(ex));
        }
    }
    void BrowseHistory(bool results,string query){
        IEnumerable<(string,string,Action)> Entries(){
            foreach(var turn in Thread.Messages.AsEnumerable().Reverse()){
                string? text=results?turn.Tool?.Result:turn.content;
                if(string.IsNullOrEmpty(text)||!text.Contains(query,StringComparison.OrdinalIgnoreCase))continue;
                var title=turn.At.ToString("HH:mm:ss")+"  ·  "+(turn.Tool?.Name??turn.role);
                yield return (title,text,()=>Preview(title,text,turn.Tool));
            }
        }
        ListPage(results?"Local results":"Chat history",Entries());
    }
    void ToolForm(SlashTool action,JsonObject args,bool inline){
        var page=PageView("/"+action.Path);
        page.Children.Add(Copy(action.Hint,p.Text,13,true));
        var fields=new Dictionary<string,TextBox>();
        foreach(string field in action.Fields){
            var spec=action.Spec.Schema?["properties"]?[field];
            string kind=action.TypeOf(field);
            var choices=spec?["enum"] is JsonArray options?string.Join(" / ",options.Select(n=>n?.ToString())):
                kind=="boolean"?"on / off":kind;
            var label=Copy(field+(action.Required.Contains(field)?" *":"")+"   ·   "+choices,p.Accent,12,true);
            label.Margin=new Thickness(0,10,0,3);page.Children.Add(label);
            var box=Field(p,field,field is "content" or "text" or "body" or "description" or "command"||kind is "array" or "object",11000);
            if(box.AcceptsReturn){box.MinHeight=60;box.MaxHeight=130;}
            box.Text=args[field]?.ToString()??"";
            if(spec?["description"] is {} hint)page.Children.Add(Copy(hint.ToString(),p.Soft,11.5));
            page.Children.Add(Input(p,box));fields[field]=box;
        }
        var warning=Copy("",p.Plot[1],12,true);
        warning.Margin=new Thickness(0,6,0,6);page.Children.Add(warning);
        bool review=action.Confirm||!prefs.YoloMode;
        var submit=Tap(p,review?"Review action":"Run tool",()=>{
            if(running!=null||Thread.Pending!=null||dialog)return;
            try{
                var values=new JsonObject();
                foreach(var (key,box) in fields)
                    if(!string.IsNullOrWhiteSpace(box.Text))values[key]=box.Text;
                var request=action.Bind(values);
                if(inline)input.Clear();
                InvokeCommand(action,request);
            }catch(Exception ex){warning.Text=MapleLink.Problem(ex);}
        },true,icon:review?Lucide.ShieldCheck:Lucide.Play);
        page.Children.Add(submit);
        page.Children.Add(Copy("Runs through "+action.Spec.Name+". Results stay local until you share them with a model.",p.Soft,11.5));
        ContentView(Scroll(page),true);
        if(fields.Values.FirstOrDefault() is {} first)first.Focus();
    }
    async void InvokeCommand(SlashTool action,Proposal proposal){
        if(running!=null||dialog||preview||Thread.Pending!=null)return;
        try{
            if(FindCommandSpec(proposal.Name) is not {} live||!ReferenceEquals(live,action.Spec)){
                Home();Error("The tool catalog changed. Reopen the command to check its fields.");return;
            }
            await RunDirect(proposal,"Command",action.Confirm);
        }catch(Exception ex){if(!life.IsCancellationRequested){Home();Error(MapleLink.Problem(ex));}}
    }
}
