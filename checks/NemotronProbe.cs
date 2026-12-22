using System.Windows;
using System.Text.RegularExpressions;

namespace MapleBar;

// Same Send button, authenticated REACH route and WPF action loop, with no
// access to real account actions. Only Toronto weather may leave the fixture.
internal sealed partial class Strip
{
    internal void ProbeNemotron(bool inbox=false){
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
                await panel.LiveNemotron(view,inbox);
                Environment.ExitCode=0;
            }catch(Exception error){Console.Error.WriteLine(error.Message);Environment.ExitCode=1;}
            finally{panel.Close();sensors.Dispose();Close();}
        };
        Application.Current.Run(this);
    }
}
internal sealed partial class MapleDesk
{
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
