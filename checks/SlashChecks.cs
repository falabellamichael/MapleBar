using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace MapleBar;

internal sealed partial class Strip
{
    internal void ProbeCommands(string mode,string path){
        Directory.CreateDirectory(path);
        Opacity=0;IsHitTestVisible=false;Left=Top=-30000;Width=497;Height=912;
        Loaded+=async (_,_)=>{
            var options=new Options{YoloMode=true,Models={[Provider.REACH]=NemotronSession.ModelId}};
            var panel=new MapleDesk(this,paint,options,new Chats());
            try{
                var view=(FrameworkElement)panel.Content;panel.Content=null;Content=view;UpdateLayout();
                if(mode=="--slash-live"){
                    history.Append(await Task.Run(sensors.Read));await Task.Delay(1100);
                    history.Append(await Task.Run(sensors.Read));
                }
                await panel.CheckCommands(view,mode,path);
                Environment.ExitCode=0;
            }catch(Exception e){Console.Error.WriteLine(e);Environment.ExitCode=1;}
            finally{panel.Close();sensors.Dispose();Close();}
        };
        Application.Current.Run(this);
    }
}

internal sealed partial class MapleDesk
{
    static void Pass(bool ok,string label){
        if(!ok)throw new InvalidOperationException("FAIL "+label);
        Console.WriteLine("PASS "+label);
    }
    static JsonObject Example(SlashTool tool){
        var sample=new JsonObject();
        foreach(var key in tool.Required){
            var rule=tool.Spec.Schema?["properties"]?[key];
            if(rule?["enum"] is JsonArray choices){sample[key]=choices[0]!.DeepClone();continue;}
            sample[key]=tool.TypeOf(key) switch{
                "boolean"=>true,"integer"=>rule?["minimum"]?.DeepClone()??JsonValue.Create(1),
                "number"=>1.25,"array"=>new JsonArray("fixture"),"object"=>new JsonObject(),
                _=>key switch{
                    "mode"=>"track","channel"=>"#example","query"=>"jazz","position"=>"1:20",
                    "value"=>tool.Operation.Split('_').Last() switch{
                        "preset"=>"quiet","auto"=>"gpu","timing"=>"fast","zero"=>"on","power"=>"0",
                        "fan"=>"30:35,50:44,65:53,80:62,89:83",_=>"950"
                    },
                    _=>"fixture"
                }
            };
        }
        if(tool.Spec.Name=="pc_window")sample["app"]="fixture";
        return sample;
    }
    internal async Task CheckCommands(FrameworkElement view,string mode,string path){
        void Click(string name){view.UpdateLayout();DeskProbe.Click(view,name);}
        async Task Send(string text){
            if(customPage)Home();
            input.Text=text;
            Click("Send");await DeskProbe.Until(()=>running==null,60);
        }
        void Capture(string name){
            view.UpdateLayout();Verify.Export(view,Path.Combine(path,name+".png"));
        }
        if(mode=="--slash-live"){
            foreach(string action in new[]{"pc status","spotify devices","spotify now","spotify queue","spotify search jazz"}){
                await Send("/"+action);
                var trace=Thread.Messages.LastOrDefault(t=>t.Tool!=null)?.Tool;
                if(trace?.Status!="Completed")Console.WriteLine("Incomplete "+action+" · "+trace?.Status+" "+trace?.Problem);
                Pass(trace?.Name==Commands.Resolve(action,out _)?.Tool?.Spec.Name&&trace?.Status=="Completed"&&
                    trace.Result?.Length>0&&Thread.Request(tools).Count==1,"read-only "+action);
            }
            NewChat();await Send("/uppercase");
            RunEditorCommand("insert","violet");Home();
            await Send("/rewrite Output just this word in all uppercase letters.");
            Click("Send to REACH");await DeskProbe.Until(()=>running==null,90);
            Pass(Thread.Messages.Last().content.Contains("VIOLET")&&Thread.Pending==null&&
                Thread.Messages.Last().ApplyEdit!=null,"live selection reply");
            Click("Apply to editor");RunEditorCommand("undo","");
            Pass(EditorSelectionOrText()=="violet","live editor undo");
            return;
        }
        CheckSlashEditor(Pass);
        editorConfirm=_=>true;
        NewChat();
        var offline=Commands;
        Pass(!offline.Search("mail").Any()&&offline.Search("/spotify").Count()==18,"disconnected catalog");
        await Send("/mail");
        Pass(slashBox==input&&matches.Length==0,"disconnected group stays local");
        if(mode=="--slash-catalog"){
            using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(15));
            tools=await DesktopTools.Catalog(timeout.Token);
            Pass(available.Any(t=>t.Name=="vivaldi_list_tabs")&&matches.Length>0,"live tools/list updates open menu");
        }else{
            tools=[..available,new("vivaldi_mail_demo","id","Read example"){
                Schema=JsonNode.Parse("""{"properties":{"id":{"type":"integer","minimum":1,"maximum":8}},"required":["id"]}""")!.AsObject(),
                ReadOnly=true},new("mobile_demo","","Write example"),new("future_tool","","Other connector")];
        }
        int toolRefresh=0,modelRefresh=0;
        loadTools=_=>{toolRefresh++;return Task.FromResult(available);};
        loadModels=(_,_)=>{modelRefresh++;return Task.FromResult(new Catalog([Model]));};
        await Send("/refresh");Pass(toolRefresh==1&&modelRefresh==1,"refresh models and tools");
        var actions=Commands.Actions.Where(x=>x.Tool!=null).ToArray();
        Pass(Commands.Roots.Count==100&&Commands.Roots.DistinctBy(x=>x.Path).Count()==100,"100 distinct roots");
        foreach(var root in Commands.Roots)
            Pass(Commands.Resolve("/"+root.Path.ToUpperInvariant(),out var rest)==root&&rest=="","resolve /"+root.Path);
        Pass(actions.Length==Commands.Search("/tools").Count(),"every action browsable");
        Pass(available.Append(CurrentWeather.Spec).All(t=>actions.Any(a=>a.Tool?.Spec.Name==t.Name)),"all tool specs reachable");
        File.WriteAllLines(Path.Combine(path,"paths.txt"),actions.Select(e=>e.Path+" | "+e.Tool!.Spec.Name+" | "+string.Join(", ",e.Tool.Fields)));
        var calls=new List<Proposal>();
        int requests=0;
        executeTool=(_,_,call,ct)=>{ct.ThrowIfCancellationRequested();calls.Add(call);return Task.FromResult("Local fixture result");};
        resolvePost=(call,ct)=>Task.FromResult(call with{Destination="Fixture / #example"});
        chat=(_,_,_,_,_,_)=>throw new InvalidOperationException("Unexpected model call");
        nativeChat=(_,_,_,_,_,_,_)=>throw new InvalidOperationException("Unexpected native call");
        input.Text="/";view.UpdateLayout();
        Pass(matches.Length==100&&optionsList.Children.Count==12&&slashMenu!.ActualHeight>150,"command list opens");
        Capture("commands");
        CommandKey(Key.Up,ModifierKeys.None);view.UpdateLayout();
        Pass(selection==99&&optionsList.Children.Count==100,"keyboard wrap and list virtualization");
        CommandKey(Key.Down,ModifierKeys.None);
        Click("/spotify");view.UpdateLayout();
        Pass(matches.Length==18&&matches.All(m=>m.Path.StartsWith("spotify "))&&calls.Count==0,"Spotify submenu");
        Capture("spotify");
        bar.Width=360;view.UpdateLayout();Capture("compact");
        Click("/spotify volume");view.UpdateLayout();Capture("volume");
        var level=Strip.Descendants(content).OfType<TextBox>().Single(b=>AutomationProperties.GetName(b)=="level");
        level.Text="101";Click("Run tool");
        Pass(calls.Count==0&&customPage,"out of range form stays open");
        level.Text="53";Click("Run tool");await DeskProbe.Until(()=>running==null);
        Pass(calls.Count==1&&calls[0].Field("level")=="53"&&input.Text=="","valid form dispatch");
        bar.Width=497;NewChat();input.Text="/spot";
        CommandKey(Key.Tab,ModifierKeys.None);
        Pass(input.Text=="/spotify "&&matches.Length==18,"Tab completes group");
        CommandKey(Key.Down,ModifierKeys.None);CommandKey(Key.Enter,ModifierKeys.None);
        Pass(customPage&&calls.Count==1,"arrow selection opens form without side effects");
        Home();input.Text="/spotify";CommandKey(Key.Escape,ModifierKeys.None);
        Pass(slashMenu==null&&input.Text=="/spotify"&&calls.Count==1,"Esc preserves draft");
        input.Text="unsent";CommandKey(Key.OemQuestion,ModifierKeys.Control);
        slashBox!.Text="/editor";CommandKey(Key.Enter,ModifierKeys.None);
        Pass(customPage&&input.Text=="unsent","Ctrl+/ preserves composer");
        RunEditorCommand("insert","alpha beta");Capture("editor");
        Click("Editor commands · Ctrl+/");slashBox!.Text="/uppercase";CommandKey(Key.Enter,ModifierKeys.None);
        Pass(EditorSelectionOrText()=="ALPHA BETA","editor palette transforms text");
        RunEditorCommand("undo","");RunEditorCommand("blank","");Home();input.Clear();
        foreach(var entry in actions){
            var action=entry.Tool!;
            var args=Example(action);
            var raw="/"+entry.Path+(args.Count==0?"":action.Spec.Name=="pc_powershell"?" fixture":" "+args.ToJsonString());
            Pass(Commands.Resolve(raw,out var leftover)==entry&&Commands.Search(entry.Path.Split(' ')[0]).Contains(entry),"menu "+entry.Path);
            var expected=action.Bind(args);
            NewChat();
            ToolForm(action,new(),false);
            view.UpdateLayout();
            var fields=Strip.Descendants(content).OfType<TextBox>().ToDictionary(AutomationProperties.GetName);
            Pass(action.Fields.All(fields.ContainsKey)&&fields.Count==action.Fields.Length,"form fields "+entry.Path);
            foreach(var (field,value) in args)fields[field].Text=value!.ToString();
            int previous=calls.Count;
            Click(action.Confirm?"Review action":"Run tool");
            await DeskProbe.Until(()=>running==null);
            if(action.Confirm){
                Pass(calls.Count==previous&&Thread.Pending?.Name==action.Spec.Name&&JsonNode.DeepEquals(Thread.Pending.Args,expected.Args),
                    "form review "+entry.Path);
                Click("Decline");
            }else Pass(calls.Count==previous+1&&calls.Last().Name==action.Spec.Name&&JsonNode.DeepEquals(calls.Last().Args,expected.Args),
                "form execution "+entry.Path);
            if(action.Required.Length>0){
                var missing=args.DeepClone().AsObject();missing.Remove(action.Required[0]);
                bool failed=false;try{action.Bind(missing);}catch(PanelError){failed=true;}
                Pass(failed,"required "+entry.Path);
            }
            NewChat();int start=calls.Count;
            await Send(raw);
            if(action.Confirm){
                Pass(calls.Count==start&&Thread.Pending?.Name==action.Spec.Name,"review first "+entry.Path);
                Click("Decline");
                Pass(Thread.Pending==null&&calls.Count==start,"decline "+entry.Path);
                await Send(raw);view.UpdateLayout();
                var accept=Strip.Descendants(transcript).OfType<Button>().First(b=>
                    new[]{"Send email","Forward email","Reply by email","Create event","Delete event","Update event","Run PowerShell",
                    "Post to Discord","Reset all tuning","Apply tuning","Delete","Run on PC"}.Contains(AutomationProperties.GetName(b)));
                Click(AutomationProperties.GetName(accept));await DeskProbe.Until(()=>running==null);
            }
            Pass(calls.Count==start+1&&calls[^1].Name==action.Spec.Name&&JsonNode.DeepEquals(calls[^1].Args,expected.Args)&&
                Thread.Request(tools).Count==1&&Thread.Pending==null&&Thread.Messages.Any(t=>t.Tool?.Status==
                    (action.Spec.Name is "pc_note" or "pc_event"?"Editor opened":"Completed")),
                "one local dispatch "+entry.Path);
        }
        Console.WriteLine($"COVERAGE {available.Length+1} specs, {actions.Length} menu actions");
        NewChat();int before=calls.Count;
        foreach(var bad in new[]{"/no-such-command","/spotify nope","/spotify volume 101","/audio volume -1",
            "/discord read #general 22","/pc status extra","/gpu reset voltage","/gpu set preset bogus",
            "/window close {\"app\":\"x\",\"pid\":123}","/spotify shuffle maybe","/spotify speed 8",
            "/spotify volume {\"level\":1,\"level\":3}","/spotify play {\"action\":\"pause\",\"query\":\"jazz\"}",
            "/spotify play {bad","/gpu check min banana","/spotify repeat wrong","/spotify queue-move 8",
            "/spotify queue-remove -1","/spotify search {\"query\":\"jazz\",\"limit\":11}"}){
            await Send(bad);
            Pass(calls.Count==before&&Thread.Messages.Count==0&&Thread.Pending==null&&input.Text==bad,"reject "+bad);
        }
        foreach(var (command,key,value) in new[]{
            ("/spotify play song with spaces","query","song with spaces"),("/SPOTIFY PLAY spotify:track:abc","uri","spotify:track:abc"),
            ("/spotify queue-move 0 4","destination_position","4"),("/spotify shuffle off","enabled","false"),
            ("/spotify volume 0","level","0"),("/spotify seek 1:20","position","1:20"),
            ("/spotify speed 1.25","rate","1.25"),("/window focus 42","pid","42"),("/weather Ottawa","city","Ottawa"),
            ("/gpu check reset factory","value","factory"),("/gpu check voltage 900","value","900")
        }){
            await Send(command);
            Pass(calls.Count==++before&&calls[^1].Field(key).Equals(value,StringComparison.OrdinalIgnoreCase),command);
        }
        await Send("/ps Write-Output test");Pass(Thread.Pending?.Field("command")=="Write-Output test"&&calls.Count==before,"/ps requires review");Click("Decline");
        await Send("/gpu set reset factory");Pass(Thread.Pending?.Field("value")=="factory"&&calls.Count==before,"legacy reset alias");Click("Decline");
        await Send("/discord send #test hello world");Pass(Thread.Pending?.Field("content")=="hello world","Discord positional post");Click("Decline");
        await Send("Discord send #test draft");Pass(Thread.Pending?.Destination=="Fixture / #example"&&calls.Count==before,"plain Discord post also verifies the channel");Click("Decline");
        resolvePost=(call,_)=>Task.FromResult(call with{Destination=""});
        await Send("/discord send #test unresolved");view.UpdateLayout();
        Pass(!Strip.Descendants(content).OfType<Button>().Single(b=>AutomationProperties.GetName(b)=="Post to Discord").IsEnabled,"unresolved channel cannot send");
        Click("Decline");prefs.YoloMode=false;
        await Send("/pc status");await Send("/spotify next");
        Pass(calls.Count==before&&Thread.Pending?.Name=="pc_status","pending action blocks a different command");
        Click("Run on PC");await DeskProbe.Until(()=>running==null);
        Pass(customPage&&calls.Count==before+1&&Thread.Request(tools).Count==1,"reviewed tool opens a local preview");
        Click("Attach to message");await Send("/attach");Pass(customPage&&Thread.Attachment!="","inspect attachment");
        await Send("/detach");Pass(Thread.Attachment==""&&!customPage,"remove attachment");
        await Send("/results");Pass(customPage,"local results");
        await Send("/history");Pass(customPage,"local history");
        await Send("/new");Pass(customPage&&Thread.Messages.Count>0,"new chat waits");
        Click("Clear and start");Pass(Thread.Messages.Count==0,"new chat confirmed");
        await Send("/attach");Pass(calls.Last().Name=="pc_file"&&customPage,"empty attachment opens picker");
        Home();NewChat();
        foreach(var cmd in new[]{"copy","export"}){await Send("/"+cmd);Pass(stateText.Text=="Empty chat","safe empty "+cmd);}
        prefs.YoloMode=true;
        catalogs[active]=new([Model]);
        foreach(string cmd in new[]{"help","settings","usage","status","provider","model","hardware","editor"}){
            await Send("/"+cmd);Pass(customPage,cmd+" page");Home();
        }
        await Send("/chat");Pass(!customPage,"home");
        await Send("/goal Finish documentation");
        Thread.Messages.Add(new Turn("user","test"));
        Pass(Thread.GoalState=="Active"&&Thread.Request(tools)[1].content.Contains("Finish documentation"),"goal in context");
        SelectProvider(Provider.Codex,false);Pass(Thread.Goal=="","isolated provider goals");SelectProvider(Provider.REACH,false);
        await Send("/goal pause");Pass(Thread.GoalState=="Paused"&&Thread.Request(tools).Count==2,"pause excludes goal");
        await Send("/goal resume");Pass(Thread.GoalState=="Active","resume goal");
        await Send("/goal done");Pass(Thread.GoalState=="Done"&&Thread.Request(tools).Count==2,"complete goal");
        await Send("/continue");Pass(input.Text.StartsWith("Continue")&&Thread.GoalState=="Active","continue prepares draft");
        await Send("/goal clear");Pass(Thread.Goal==""&&goalBar.Child==null,"clear goal");
        await Send("/goal");Pass(customPage,"goal controls");
        await Send("/goal start Check examples");Pass(Thread.Goal=="Check examples"&&input.Text.StartsWith("Continue"),"start goal");
        NewChat();Pass(Thread.Goal=="","new chat clears goal");
        var prompts=new List<List<Turn>>();
        string answer="Edited";
        nativeChat=async (session,model,messages,result,emit,ct,stats)=>{
            requests++;
            var body=JsonSerializer.SerializeToNode(session.Request(model,messages,result))!;
            if(body["tools"]!=null||messages.Count!=2)throw new Exception("Editor received unexpected context");
            prompts.Add(messages);
            var data="data: "+JsonSerializer.Serialize(new {choices=new[]{new {index=0,delta=new{content=answer},finish_reason="stop"}}})+"\ndata: [DONE]\n";
            await MapleLink.StreamReply(new StringReader(data),emit,ct,stats,session.Call);
        };
        int count=calls.Count;
        RunEditorCommand("insert","Private preface then sample");
        var editor=editors.GetValue(Thread,_=>throw new InvalidOperationException()).Body;
        foreach(var name in SlashCatalog.Writing.Keys){
            editor.Select(editor.Text.Length-6,6);
            await Send("/"+name+" extra context");
            Pass(customPage&&prompts.Count==requests,"review before /"+name);
            Click("Send to REACH");await DeskProbe.Until(()=>running==null);
            Pass(prompts.Count==requests&&prompts.Last()[1].content.Contains("extra context")&&
                prompts.Last()[1].content.Contains("sample")&&!prompts.Last()[1].content.Contains("Private")&&
                Thread.Messages.Last().ApplyEdit!=null&&Thread.Pending==null&&calls.Count==count,"isolated native /"+name);
        }
        Pass(requests==22,"all 22 assistant requests");
        Click("Apply to editor");Pass(editor.Text=="Private preface then Edited","reply applied to captured selection");
        RunEditorCommand("undo","");Pass(editor.Text.EndsWith("sample"),"one undo restores original selection");
        Pass(!Thread.Messages.Last().ApplyEdit!(this,"stale"),"old answer cannot overwrite edits");
        prefs.Models[active]="fixture";
        chat=(_,_,messages,emit,ct,stats)=>{
            prompts.Add(messages);stats.Text(answer);emit(answer);return Task.CompletedTask;
        };
        answer="~~~maple_tool\n{\"name\":\"pc_status\",\"arguments\":{}}\n~~~";
        await Send("/rewrite");Click("Send to REACH");await DeskProbe.Until(()=>running==null);
        Pass(calls.Count==count&&Thread.Pending==null&&Thread.Messages.Last().ApplyEdit==null,"assistant tool injection blocked");
        answer="Plain reply";
        await Send("//ps literal");Pass(prompts.Last().Last().content=="/ps literal"&&calls.Count==count,"literal slash");
        await Send("normal message");Pass(prompts.Last().Last().content=="normal message"&&Thread.Messages.Last().content==answer,"normal chat unaffected");
        editorConfirm=_=>true;NewChat();
    }
}
