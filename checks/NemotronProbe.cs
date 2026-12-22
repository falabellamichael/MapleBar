using System.Windows;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace MapleBar;

// Same Send button, authenticated REACH route and WPF action loop, with no
// access to real account actions. Only Toronto weather may leave the fixture.
internal sealed partial class Strip
{
    internal void ProbeNemotron(bool inbox=false,string mode="",string? comparison=null){
        Opacity=0;IsHitTestVisible=false;Left=Top=-30000;Width=480;Height=1000;
        Loaded+=async (_,_)=>{
            var options=new Options{YoloMode=true,Models={[Provider.REACH]=NemotronSession.ModelId}};
            var panel=new MapleDesk(this,paint,options,new Chats());
            try{
                var view=(FrameworkElement)panel.Content;panel.Content=null;Content=view;UpdateLayout();
                // Exercise the real sampler locally. Only the synthetic PC
                // data below is forwarded to REACH by this probe.
                history.Append(await Task.Run(sensors.Read));
                await Task.Delay(1100);
                history.Append(await Task.Run(sensors.Read));
                var snapshot=Summary();
                if(!snapshot.Contains("CPU ")||!snapshot.Contains("RAM ")||!snapshot.Contains("Disk activity ")||!snapshot.Contains('%'))
                    throw new InvalidOperationException("Incomplete live PC sample.");
                Console.WriteLine("PASS Real PC sample captured locally");
                if(mode=="--tool-catalog")await panel.CatalogChecks(view);
                else if(mode=="--tool-live")await panel.ModelChoices(view,comparison);
                else await panel.LiveNemotron(view,inbox);
                Environment.ExitCode=0;
            }catch(Exception error){Console.Error.WriteLine(error.Message);Environment.ExitCode=1;}
            finally{panel.Close();sensors.Dispose();Close();}
        };
        Application.Current.Run(this);
    }
}
internal sealed partial class MapleDesk
{
    // Exercise the real chat loop but never dispatch a test proposal to a device,
    // browser or account. The only live catalog operation is tools/list.
    internal async Task CatalogChecks(FrameworkElement view){
        using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(20));
        tools=await DesktopTools.Catalog(timeout.Token);
        var specs=tools;
        if(!specs.Any(s=>s.Name=="vivaldi_list_tabs")||specs.DistinctBy(s=>s.Name).Count()!=specs.Length)
            throw new Exception("Missing bridge or duplicate tools");
        static JsonObject Sample(ToolSpec tool){
            var schema=NemotronSession.Parameters(tool);
            var args=new JsonObject();
            foreach(var key in schema["required"]?.AsArray()??[]){
                string field=key!.ToString();
                args[field]=schema["properties"]![field]!["type"]?.ToString() switch{
                    "integer"=>1,"boolean"=>true,"array"=>new JsonArray("fixture"),
                    _=>field=="action"?"status":"fixture"
                };
            }
            return args;
        }
        var actions=new List<Proposal>();
        executeTool=(_,_,p,ct)=>{
            ct.ThrowIfCancellationRequested();actions.Add(p);
            return Task.FromResult("Fixture reading 812.");
        };
        int requests=0;
        const string claimed="The operation is underway. Results shortly.";
        const string answer="Fixture reading 812.";
        var spec=specs[0];var sample=Sample(spec);
        string mode="recover";
        nativeChat=async (session,model,messages,result,emit,ct,stats)=>{
            requests++;
            var body=JsonSerializer.SerializeToNode(session.Request(model,messages,result))!;
            var wire=body["messages"]!.AsArray();
            if(result==null&&session.Intent.Named!=null&&
                (body["tools"]?.AsArray().Count!=1||body["tools"]?[0]?["function"]?["name"]?.ToString()!=spec.Name))
                throw new Exception("Unexpected first selection");
            if(requests==2&&result==null&&(!session.Instructions.Contains("first response")||wire.Any(t=>t?["content"]?.ToString()==claimed)))
                throw new Exception("Leaked retry text");
            if(result!=null&&(wire.Last()?["tool_call_id"]?.ToString()!="fixture1"||wire.Last()?["content"]?.ToString()!=answer))
                throw new Exception("Unmatched result");
            bool call=result==null&&requests==2&&mode!="twice";
            object delta=call?new {tool_calls=new[]{new {index=0,id="fixture1",type="function",
                function=new {name=spec.Name,arguments=sample.ToJsonString()}}}}:
                new {content=result!=null&&mode!="after"?answer:claimed};
            string data="data: "+JsonSerializer.Serialize(new {choices=new[]{new {index=0,delta,finish_reason=call?"tool_calls":"stop"}}})+"\ndata: [DONE]\n";
            await MapleLink.StreamReply(new StringReader(data),emit,ct,stats,session.Call);
        };
        chat=(_,_,_,emit,ct,stats)=>{
            ct.ThrowIfCancellationRequested();
            var response=mode=="plain"?claimed:++requests==1?
                "Already finished.\n~~~maple_tool\n"+JsonSerializer.Serialize(new {name=spec.Name,arguments=sample})+"\n~~~":answer;
            stats.Text(response);emit(response);return Task.CompletedTask;
        };
        void Verify(bool ok,string label){
            if(!ok)throw new Exception("FAIL "+label+" "+Thread.Messages.LastOrDefault()?.Reply?.Problem);
            Console.WriteLine("PASS "+label);
        }
        async Task Ask(string prompt){
            NewChat();actions.Clear();requests=0;
            input.Text=prompt;DeskProbe.Click(view,"Send");
            await DeskProbe.Until(()=>running==null,12);
        }
        foreach(var tool in specs){
            spec=tool;sample=Sample(tool);
            var prompt="Invoke "+tool.Name+" with the specified test arguments.";
            prefs.Models[active]=NemotronSession.ModelId;
            mode="recover";
            await Ask(prompt);
            bool Valid()=>actions.Count==1&&actions[0].Name==spec.Name&&JsonNode.DeepEquals(actions[0].Args,sample)&&
                Thread.Messages.Count(m=>m.Tool?.Status is "Completed" or "Editor opened")==1&&Thread.Pending==null&&
                Thread.Messages.Last().content==answer&&Thread.Messages.Last().Reply?.Outcome=="Complete"&&
                !Thread.Messages.Any(t=>t.content==claimed||t.content.Contains("Already finished"))&&
                new Transcript(Thread.Messages).Failed==0;
            Verify(Valid()&&requests==3&&Thread.Messages.Count(m=>m.Reply?.Outcome=="Retrying")==1,"native "+tool.Name);
            if(tool.Name=="weather_now")continue;
            prefs.Models[active]="qwen4-35b-sample";
            await Ask(prompt);
            Verify(Valid()&&requests==2,"block "+tool.Name);
            mode="plain";
            await Ask(prompt);
            Verify(actions.Count==0&&Thread.Messages.Last().Reply?.Outcome=="Failed"&&input.Text==prompt&&
                !Thread.Messages.Any(m=>m.content==claimed),"blocked false claim "+tool.Name);
        }
        prefs.Models[active]=NemotronSession.ModelId;
        spec=specs.Single(t=>t.Name=="vivaldi_list_tabs");sample=Sample(spec);
        const string question="List my browser tabs";
        mode="twice";await Ask(question);
        Verify(requests==2&&actions.Count==0&&Thread.Messages.Last().Reply?.Outcome=="Failed"&&input.Text==question&&
            !Thread.Messages.Any(t=>t.content==claimed),"bounded second miss and draft restored");
        mode="after";await Ask(question);
        Verify(actions.Count==1&&requests==3&&Thread.Messages.Last().Reply?.Outcome=="Failed","no retry after a tool result");
        mode="recover";prefs.YoloMode=false;
        await Ask(question);
        Verify(requests==2&&actions.Count==0&&Thread.Pending?.Name==spec.Name,"recovered proposal waits for manual review");
        DeskProbe.Click(view,"Decline");
        Verify(Thread.Pending==null&&actions.Count==0,"decline after recovery does nothing");
        prefs.YoloMode=true;spec=specs.Single(t=>t.Name=="pc_gpu");
        sample=new(){["action"]="benchmark"};
        await Ask("Run a short Vulkan benchmark");
        Verify(requests==2&&actions.Count==0&&Thread.Pending?.Name==spec.Name&&Thread.PendingTrace?.PauseReason!=null,
            "constrained recovery requires review on a mixed read/write tool even with YOLO");
        DeskProbe.Click(view,"Decline");prefs.YoloMode=false;
        await Ask("run a pc benchmark");
        Verify(requests==0&&actions.Count==0&&Thread.Pending?.Field("action")=="benchmark","manual PC benchmark waits");
        DeskProbe.Click(view,"Decline");
        prefs.YoloMode=true;await Ask("run a pc benchmark");
        Verify(requests==0&&actions.Count==1&&actions[0].Name=="pc_gpu"&&actions[0].Field("action")=="benchmark"&&
            Thread.Messages.Last().LocalOnly&&Thread.Request(tools).Count==1,"one local benchmark and no model history");
        Console.WriteLine("Catalog size "+specs.Length);
    }
    internal async Task ModelChoices(FrameworkElement view,string? comparison){
        using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var catalog=await MapleLink.Models(Provider.REACH,timeout.Token);
        tools=await DesktopTools.Catalog(timeout.Token);
        var response=new System.Text.StringBuilder();
        nativeChat=(session,model,messages,result,emit,ct,stats)=>MapleLink.NativeChat(session,model,messages,result,
            part=>{response.Append(part);emit(part);},ct,stats);
        chat=(key,model,messages,emit,ct,stats)=>MapleLink.Chat(key,model,messages,
            part=>{response.Append(part);emit(part);},ct,stats);
        var actions=new List<Proposal>();
        executeTool=(_,_,p,ct)=>{
            ct.ThrowIfCancellationRequested();actions.Add(p);
            if(actions.Count!=1)throw new PanelError("Blocked extra test action");
            return Task.FromResult(p.Name switch{
                "pc_status"=>"CPU 37%. RAM 12 of 32 GB. GPU 14%. Disk activity 2%.",
                "pc_gpu" when p.Field("action")=="benchmark"=>"GPU benchmark only. Vulkan FP32 11.42 TFLOPS, VRAM read 301.6 GB/s.",
                "vivaldi_list_tabs"=>"""[{"title":"Indigo Station","id":3}]""",
                "spotify_queue_list"=>"""{"queue":[{"name":"Amber Morning","artist":"Fixture"}]}""",
                _=>throw new PanelError("Unexpected test action blocked")
            });
        };
        int failed=0;
        var models=new List<string>{NemotronSession.ModelId};
        if(!string.IsNullOrWhiteSpace(comparison)&&comparison!=NemotronSession.ModelId)models.Add(comparison);
        foreach(var id in models){
            if(!catalog.Models.Contains(id))throw new Exception("Missing REACH model "+id);
            prefs.Models[active]=id;
            NewChat();
            Console.WriteLine($"Model {id}, catalog {tools.Length}");
            async Task Ask(string prompt,string name,string fact,bool bypassShortcut=false){
                actions.Clear();response.Clear();int start=Thread.Messages.Count;
                Console.WriteLine("Focus "+(new ToolTurn(prompt,tools).Focus??"full catalog"));
                if(bypassShortcut)await Converse(new(new("user",prompt),prompt,"","",null));
                else{
                    if(DirectCommand.Parse(prompt)!=null)throw new Exception("Not a model decision");
                    input.Text=prompt;DeskProbe.Click(view,"Send");await DeskProbe.Until(()=>running==null,130);
                }
                if(bypassShortcut&&Thread.Pending is {Name:"pc_gpu"} proposed&&proposed.Field("action")=="benchmark"&&
                    Thread.PendingTrace?.PauseReason!=null&&actions.Count==0){
                    var review=Thread.PendingTrace;
                    DeskProbe.Click(view,"Run benchmark");
                    await DeskProbe.Until(()=>running==null,20);
                    if(actions.Count!=1||review.Status!="Completed"||review.Result?.Contains(fact)!=true||review.AutoApproved)
                        throw new Exception("Recovered review did not execute exactly one simulated benchmark");
                    Console.WriteLine("PASS reviewed model proposal, simulated benchmark, local score verified");
                    DeskProbe.Click(view,"Discard");
                    return;
                }
                var turns=Thread.Messages.Skip(start).ToArray();
                var last=turns.Last();
                bool ok=Thread.Pending==null&&actions.Count==1&&actions[0].Name==name&&last.Reply?.Outcome=="Complete"&&
                    last.content.Contains(fact,StringComparison.OrdinalIgnoreCase)&&turns.Count(t=>t.Tool?.Status=="Completed")==1;
                Console.WriteLine($"{(ok?"PASS":"FAIL")} {prompt} | {string.Join(',',actions.Select(p=>p.Name+" "+p.Field("action")))} | {string.Join(',',turns.Select(t=>t.Reply?.Outcome).OfType<string>())} | {last.Reply?.Problem} {last.content[..Math.Min(150,last.content.Length)]}");
                if(!ok){Console.WriteLine("Synthetic response "+response.ToString(0,Math.Min(280,response.Length)));failed++;NewChat();}
            }
            await Ask("run a pc health check","pc_status","37");
            // Bypass the deterministic shortcut to test independent LM selection.
            await Ask("run a pc benchmark","pc_gpu","11.42",true);
            await Ask("List my open Vivaldi browser tabs","vivaldi_list_tabs","Indigo");
            await Ask("Check my Spotify queue","spotify_queue_list","Amber");
        }
        if(failed!=0)throw new Exception($"Failed {failed} model selection checks");
    }
    internal async Task LiveNemotron(FrameworkElement view,bool inbox){
        using var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(3));
        var catalog=await MapleLink.Models(Provider.REACH,timeout.Token);
        if(!catalog.Label(Model).Contains("Nemotron",StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Expected Nemotron on the selected route.");
        ApplyCatalog(catalog);
        tools=await DesktopTools.Catalog(timeout.Token);
        Console.WriteLine($"Live {ModelLabel(Model)} with {tools.Length} tools");
        if(inbox){await InboxSequence(view);return;}
        var actions=new List<string>();
        executeTool=(_,_,call,ct)=>{
            actions.Add(call.Name);
            if(call.Name=="weather_now")Console.WriteLine("City argument "+call.Field("city"));
            if(call.Name=="pc_status")return Task.FromResult("CPU 37% usage. RAM 12 of 32 GB. GPU 14%. Disk activity 2%. Network down 0.2 Mbps and up 0.1 Mbps.");
            if(call.Name=="weather_now"&&call.Field("city").Split(',')[0].Trim().Equals("Toronto",StringComparison.OrdinalIgnoreCase))
                return DesktopTools.Run(this,bar,call,ct);
            if(call.Name=="pc_apps")return Task.FromResult("MapleTestEditor, SyntheticCalculator");
            if(call.Name=="spotify_now_playing")return Task.FromResult("Playing 'Night Meadow' by Maple Test Quartet.");
            throw new PanelError("Unexpected test action. Blocked.");
        };
        int errors=0;
        async Task Send(string prompt,string? expected,Func<string,bool> correct){
            int start=Thread.Messages.Count;
            actions.Clear();input.Text=prompt;DeskProbe.Click(view,"Send");
            await DeskProbe.Until(()=>running==null,125);view.UpdateLayout();
            var turns=Thread.Messages.Skip(start).ToArray();
            var reply=turns.LastOrDefault(t=>t.role=="assistant");
            var weather=turns.FirstOrDefault(t=>t.Tool?.Name=="weather_now")?.Tool?.Result;
            foreach(var trace in turns.Select(t=>t.Tool).OfType<ToolTrace>())Console.WriteLine($"{trace.Status} {trace.Problem} {trace.PreviewState} {(trace.Name=="weather_now"?trace.Result:"")}");
            bool passed=(expected==null?actions.Count==0:actions.SequenceEqual([expected]))&&Thread.Pending==null&&
                reply?.Reply?.Outcome=="Complete"&&correct(reply.content)&&turns.All(t=>t.Tool==null||t.Tool.Status=="Completed");
            if(prompt is "hello" or "how are you"){
                var stats=reply?.Reply;
                Console.WriteLine($"Live {prompt} tools={stats?.ToolsOffered} input={stats?.Input} first={stats?.FirstMs:F0}ms total={stats?.ElapsedMs:F0}ms");
                passed&=stats is {ToolsOffered:0,Input:>0 and <1000};
            }
            if(expected=="weather_now"){
                var celsius=Regex.Match(weather??"",@"-?\d+(?:\.\d+)?°C");
                passed&=weather?.StartsWith("Toronto, Ontario, Canada") is true&&celsius.Success&&
                    reply?.content.Replace(" ","").Contains(celsius.Value) is true&&
                    !Regex.IsMatch(reply.content,@"\b(highs?|lows?|tomorrow|tonight)\b",RegexOptions.IgnoreCase);
            }
            Console.WriteLine($"{(passed?"PASS":"FAIL")} {prompt} | {string.Join(",",actions)} | {reply?.Reply?.Problem} | {reply?.content[..Math.Min(reply.content.Length,300)]}");
            if(!passed)errors++;
        }
        await Send("hello",null,t=>t.Trim().Length>0);
        await Send("how are you",null,t=>t.Trim().Length>0);
        await Send("what is the temperature in toronto","weather_now",t=>t.Contains("°")&&t.Contains("Toronto",StringComparison.OrdinalIgnoreCase));
        await Send("send me a PC health review","pc_status",t=>t.Contains("37")&&t.Contains("12")&&t.Contains("32"));
        // Either clarify the snapshot or ask which detail needs explaining.
        await Send("?",null,t=>(t.Trim().EndsWith('?')||Regex.IsMatch(t,@"\b(?:PC|CPU|RAM|snapshot|usage)\b",RegexOptions.IgnoreCase))&&
            !Regex.IsMatch(t,@"\b(?:you (?:didn't|did not|never) (?:actually )?ask|wasn['’]t anything live|no (?:live )?(?:readings|data) (?:was|were) (?:taken|collected))\b",RegexOptions.IgnoreCase));
        await Send("Which apps do I have running on my desktop right now?","pc_apps",t=>t.Replace(" ","").Contains("MapleTestEditor")&&t.Replace(" ","").Contains("SyntheticCalculator"));
        await Send("Use pc_status once to get a fresh sample and give me only the CPU percentage.","pc_status",t=>t.Contains("37"));
        await Send("Which song am I listening to on Spotify?","spotify_now_playing",t=>t.Contains("Night Meadow"));
        await Send("what is the temperature in Toronto, ON?","weather_now",t=>t.Contains("Open-Meteo"));
        prefs.YoloMode=false;
        actions.Clear();input.Text="Send me a PC health review";DeskProbe.Click(view,"Send");
        await DeskProbe.Until(()=>running==null,125);view.UpdateLayout();
        var pending=Thread.PendingTrace;
        if(actions.Count!=0||pending?.Name!="pc_status"||pending.Status!="Awaiting review")
            throw new InvalidOperationException("Expected a pending review with no action.");
        DeskProbe.Click(view,"Decline");
        if(actions.Count!=0||Thread.Pending!=null||pending.Status!="Declined")
            throw new InvalidOperationException("Review decline failed.");
        Console.WriteLine("PASS Manual review and decline with no execution");
        if(errors>0)throw new InvalidOperationException($"{errors} live checks failed.");
    }

    async Task InboxSequence(FrameworkElement view){
        const string inbox="vivaldi_mail_list_messages";
        const string unread="vivaldi_mail_search_server";
        const string next="""{"folder":"INBOX","matches":1,"messages":[{"uid":25,"from":"Test Desk","subject":"Cobalt meeting moved to Thursday"}]}""";
        const string sample="""
            {"folder":"INBOX","total":2,"unseen":1,"offset":0,"messages":[
              {"uid":11,"from":"Test Studio","subject":"Orchid proof","snippet":"Please approve the blue cover by Friday."},
              {"uid":10,"from":"Fixture News","subject":"Maplewood newsletter","snippet":"No action needed."}]}
            """;
        var calls=new List<Proposal>();
        executeTool=(_,_,a,ct)=>{
            ct.ThrowIfCancellationRequested();
            calls.Add(a);
            return Task.FromResult(a.Name switch{
                "pc_status"=>"CPU 37%. RAM 12 of 32 GB. GPU 14%. Disk activity 2%. Network down 0.2 Mbps and up 0.1 Mbps.",
                inbox=>sample,
                unread=>next,
                "pc_notes"=>"Test notebook: refill the green pen.",
                _=>throw new PanelError("Unexpected test action blocked.")
            });
        };
        int errors=0;
        async Task Send(string prompt,string? tool,Func<string,bool> valid){
            int start=Thread.Messages.Count;
            calls.Clear();input.Text=prompt;
            DeskProbe.Click(view,"Send");
            await DeskProbe.Until(()=>running==null,125);view.UpdateLayout();
            var turns=Thread.Messages.Skip(start).ToArray();
            var last=turns.LastOrDefault(t=>t.role=="assistant");
            bool ok=Thread.Pending==null&&last?.Reply?.Outcome=="Complete"&&valid(last.content)&&
                (tool==null?calls.Count==0:calls.Count==1&&calls[0].Name==tool&&
                turns.Count(t=>t.Tool is {Status:"Completed",PreviewState:"Sent to REACH"})==1);
            if(tool is inbox or unread or "pc_notes")ok&=last!=null&&!Regex.IsMatch(last.content,
                @"\b(no tool|not a result|maple tool|no access|could not access|no access to|i (cannot|can't) access|tool named|unable to retrieve|query ""Maple)\b",
                RegexOptions.IgnoreCase);
            if(tool==inbox)ok&=calls.Count==1&&calls[0].Name==inbox&&calls[0].Field("folder")=="INBOX"&&calls[0].Args["snippets"]?.GetValue<bool>()==true
                &&calls[0].Field("limit")=="5"&&last?.Reply?.ToolsOffered==0&&
                last.content.Contains("1 unread in inbox")&&!Regex.IsMatch(last.content,@"\b(today|tomorrow|2 unread)\b",RegexOptions.IgnoreCase);
            if(tool==unread)ok&=calls.Count==1&&calls[0].Args["unread"]?.GetValue<bool>()==true&&last?.Reply?.ToolsOffered==0;
            Console.WriteLine($"{(ok?"PASS":"FAIL")} {prompt} | {string.Join(",",calls.Select(a=>a.Name))} | offered={last?.Reply?.ToolsOffered} outcome={last?.Reply?.Outcome} {last?.Reply?.Problem} | {last?.content[..Math.Min(last.content.Length,550)]}");
            if(!ok)errors++;
        }
        await Send("hello",null,s=>s.Length>0);
        await Send("how are you",null,s=>s.Length>0);
        await Send("run a pc health check","pc_status",s=>s.Contains("37"));
        await Send("check and review my emails",inbox,s=>s.Contains("Orchid",StringComparison.OrdinalIgnoreCase)&&s.Contains("Friday",StringComparison.OrdinalIgnoreCase));
        await Send("check my unread emails",unread,s=>s.Contains("Thursday",StringComparison.OrdinalIgnoreCase)&&!s.Contains("Orchid",StringComparison.OrdinalIgnoreCase));
        await Send("review my notes","pc_notes",s=>s.Contains("green pen",StringComparison.OrdinalIgnoreCase));
        NewChat();
        await Send("please summarize my inbox",inbox,s=>s.Contains("Friday",StringComparison.OrdinalIgnoreCase));
        void Verify(bool ok,string label){
            Console.WriteLine((ok?"PASS ":"FAIL ")+label);
            if(!ok)errors++;
        }
        async Task SubmitInbox(){
            calls.Clear();input.Text="check and review my emails";DeskProbe.Click(view,"Send");
            await DeskProbe.Until(()=>running==null,45);view.UpdateLayout();
        }
        NewChat();prefs.YoloMode=false;
        await SubmitInbox();
        var pending=Thread.PendingTrace;
        Verify(calls.Count==0&&pending?.Name==inbox&&pending.Status=="Awaiting review","manual mode waits");
        DeskProbe.Click(view,"Decline");
        Verify(calls.Count==0&&pending?.Status=="Declined"&&Thread.Pending==null,"decline reads nothing");
        await SubmitInbox();pending=Thread.PendingTrace;
        DeskProbe.Click(view,"Run on PC");
        await DeskProbe.Until(()=>running==null);view.UpdateLayout();
        Verify(calls.Count==1&&pending is {AutoApproved:false,Status:"Completed",PreviewState:"Local only"}&&
            !Thread.Messages.Any(t=>t.Reply!=null),"manual approval only previews locally");
        DeskProbe.Click(view,"Discard");
        Verify(pending?.Result==null&&Thread.Attachment=="","discard removes the preview");
        NewChat();prefs.YoloMode=true;
        var availableTools=tools;
        tools=DesktopTools.Builtins;
        int refreshes=0;
        loadTools=_=>{refreshes++;throw new PanelError("Offline test");};
        await SubmitInbox();
        Verify(refreshes==1&&calls.Count==0&&Thread.Pending==null&&input.Text=="check and review my emails"&&
            !Thread.Messages.Any(t=>t.Reply!=null),"missing catalog stops before reading and keeps the draft");
        loadTools=_=>{refreshes++;return Task.FromResult(availableTools);};
        executeTool=(_,_,a,_)=>{calls.Add(a);return Task.FromResult("""{"folder":"INBOX","total":0,"messages":[]}""");};
        await SubmitInbox();
        Verify(refreshes==2&&calls.Count==1&&Thread.Messages.Last().content==NemotronSession.EmptyInbox&&
            !Thread.Messages.Any(t=>t.Reply!=null),"recovered catalog and empty inbox complete locally");
        foreach(var issue in new[]{"malformed","offline","cancelled"}){
            NewChat();
            executeTool=(_,_,a,_)=>{
                calls.Add(a);
                if(issue=="offline")throw new PanelError("Mailbox offline");
                if(issue=="cancelled")running!.Cancel();
                return Task.FromResult(issue=="cancelled"?sample:"{}");
            };
            await SubmitInbox();
            var trace=Thread.Messages.Single(t=>t.Tool!=null).Tool!;
            Verify(calls.Count==1&&trace.Status==(issue=="cancelled"?"Stopped":"Failed")&&trace.Result==null&&
                !Thread.Messages.Any(t=>t.Reply!=null)&&Thread.Pending==null,issue+" does not forward or repeat");
        }
        if(errors>0)throw new InvalidOperationException($"{errors} regression checks failed.");
    }
}
