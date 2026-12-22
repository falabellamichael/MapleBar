using System.Diagnostics;
using System.IO;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace MapleBar;

internal sealed partial class Strip
{
    internal void ProbeControls(string mode){
        Opacity=0;IsHitTestVisible=false;Left=-30000;Top=-30000;Width=426;Height=950;
        Loaded+=async (_,_)=>{
            var panel=new MapleDesk(this,paint,new Options{YoloMode=true},new Chats());
            try{
                var view=(FrameworkElement)panel.Content;panel.Content=null;Content=view;
                UpdateLayout();
                await panel.CheckControls(view,mode);
                Environment.ExitCode=0;
            }catch(Exception e){
                Console.Error.WriteLine(e is PanelError?e.Message:e.GetType().Name+" at "+e.StackTrace);
                Environment.ExitCode=1;
            }finally{panel.Close();sensors.Dispose();Close();}
        };
        Application.Current.Run(this);
    }
}

internal sealed partial class MapleDesk
{
    internal async Task CheckControls(FrameworkElement view,string mode){
        static void VerifyControl(bool good,string label){
            if(!good)throw new PanelError("FAIL "+label);
            Console.WriteLine("PASS "+label);
        }
        async Task SendText(string prompt){
            input.Text=prompt;
            DeskProbe.Click(view,"Send");
            await DeskProbe.Until(()=>running==null,100);
            view.UpdateLayout();
        }
        if(mode=="--thinking"){
            // Exercise the actual Send/Stop buttons, with no model, network or device access.
            bool Active()=>thinking.IsVisible&&thinking.HasAnimatedProperties==SystemParameters.ClientAreaAnimation
                &&input.IsReadOnly&&AutomationProperties.GetName(send)=="Stop"
                &&Strip.Descendants(send).OfType<ChatIcon>().Single().Kind==Lucide.Square;
            bool Idle()=>!thinking.IsVisible&&!thinking.HasAnimatedProperties&&!input.IsReadOnly
                &&placeholder.Text==InputHint&&AutomationProperties.GetName(send)=="Send"
                &&Strip.Descendants(send).OfType<ChatIcon>().Single().Kind==Lucide.ArrowUp;
            const string request="~~~maple_tool\n{\"name\":\"pc_status\",\"arguments\":{}}\n~~~";
            var stream=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var plan=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var tool=new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            var answer=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            int calls=0;
            chat=async (_,_,_,emit,token,_)=>{
                if(++calls==1){
                    await stream.Task.WaitAsync(token);
                    emit("Checking.\n");
                    await plan.Task.WaitAsync(token);
                    emit(request);
                }else{
                    await answer.Task.WaitAsync(token);
                    emit("Finished.");
                }
            };
            executeTool=(_,_,_,token)=>tool.Task.WaitAsync(token);
            VerifyControl(Idle(),"no clock while idle");
            input.Text="Please look at the computer for me.";
            DeskProbe.Click(view,"Send");
            await Task.Delay(150);
            double phase=thinking.Phase;
            await Task.Delay(210);
            VerifyControl(Active()&&placeholder.Text=="Thinking…"&&
                (thinking.Phase!=phase)==SystemParameters.ClientAreaAnimation,"first text wait respects Windows animations");
            main.Visibility=Visibility.Collapsed;
            VerifyControl(!thinking.HasAnimatedProperties,"hidden composer releases its clock");
            main.Visibility=Visibility.Visible;
            stream.SetResult();
            await DeskProbe.Until(()=>stateText.Text=="Replying");
            VerifyControl(Active()&&placeholder.Text=="Replying…","resumes on return and stays on during streaming");
            plan.SetResult();
            await DeskProbe.Until(()=>stateText.Text=="Working");
            VerifyControl(Active()&&placeholder.Text=="Working…","active during simulated tool execution");
            tool.SetResult("Sample result");
            await DeskProbe.Until(()=>stateText.Text=="Continuing");
            VerifyControl(Active()&&placeholder.Text=="Continuing…","active while waiting for follow-up");
            answer.SetResult();
            await DeskProbe.Until(()=>running==null);
            VerifyControl(Idle()&&Thread.Messages.Last().content=="Finished.","successful reply stops animation");
            var release=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            chat=async (_,_,_,emit,token,stats)=>{
                foreach(string part in new[]{"Go","Go","~~~map"}){
                    stats.Text(part);emit(part);
                }
                await release.Task.WaitAsync(token);
                string rest=request[6..];
                stats.Text(rest);emit(rest);
            };
            prefs.YoloMode=false;
            input.Text="Check first paint";
            DeskProbe.Click(view,"Send");
            await DeskProbe.Until(()=>Strip.Descendants(view).OfType<TextBlock>().Any(t=>t.Text=="GoGo"));
            VerifyControl(Active()&&Thread.Pending==null,"first burst paints before completion and split tool marker stays hidden");
            release.SetResult();
            await DeskProbe.Until(()=>running==null);
            VerifyControl(Idle()&&Thread.Pending?.Name=="pc_status","split action is proposed only after completion");
            DeskProbe.Click(view,"Decline");
            chat=(_,_,_,_,token,_)=>Task.Delay(Timeout.Infinite,token);
            input.Text="Sample cancellation";
            DeskProbe.Click(view,"Send");
            DeskProbe.Click(view,"Stop");
            await DeskProbe.Until(()=>running==null);
            VerifyControl(Idle()&&input.Text=="Sample cancellation","Stop restores draft and removes animation");
            chat=(_,_,_,_,_,_)=>throw new PanelError("Simulated failure");
            await SendText("Sample failure");
            VerifyControl(Idle()&&input.Text=="Sample failure","failed reply restores draft and removes animation");
            prefs.YoloMode=false;
            chat=(_,_,_,emit,_,_)=>{emit(request);return Task.CompletedTask;};
            await SendText("Another example");
            VerifyControl(Idle()&&Thread.Pending!=null,"approval waits without a running clock");
            return;
        }
        if(mode=="--pc-model"){
            using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(12));
            tools=await DesktopTools.Catalog(timeout.Token);
            Console.WriteLine($"Offered {tools.Length} actions, {DesktopTools.Instructions(tools,true).Length} instruction characters");
            int calls=0;
            var traceNames=new List<string>();
            executeTool=(_,_,action,_)=>{
                traceNames.Add(action.Name);
                if(action.Name=="spotify_now_playing")return Task.FromResult("Synthetic test player. The song is Example by Maple.");
                throw new PanelError("Unexpected test tool");
            };
            chat=(key,model,turns,emit,token,info)=>{
                if(++calls>2)throw new PanelError("Unexpected extra request");
                return MapleLink.Chat(key,model,turns,emit,token,info);
            };
            await SendText("Use spotify_now_playing to check which artist I'm listening to on Spotify. Answer from the result with the artist name only.");
            VerifyControl(calls==2&&traceNames.SequenceEqual(new[]{"spotify_now_playing"})&&Thread.Messages.Last().content.Contains("Maple",StringComparison.OrdinalIgnoreCase),
                $"REACH generated a Spotify tool request and used synthetic output ({calls} replies, {traceNames.Count} actions)");
            return;
        }
        chat=(_,_,_,_,_,_)=>throw new PanelError("Unexpected model call in local control test");
        async Task<string> Direct(string prompt,string expected){
            int before=Thread.Messages.Count;
            await SendText(prompt);
            var added=Thread.Messages.Skip(before).ToList();
            var trace=added.Select(t=>t.Tool).SingleOrDefault(t=>t!=null);
            if(trace?.Status!="Completed"||trace.Name!=expected||trace.PreviewState!="Local only"||added.Last().role!="local")
                throw new PanelError("Local control failed for "+expected+" "+trace?.Problem);
            return trace.Result??"";
        }
        if(mode=="--reset-check"){
            var previewReset=await Direct("Check GPU reset","pc_gpu");
            VerifyControl(previewReset.Contains("Validated reset factory")&&previewReset.Contains("No change."),
                "read-only reset check reaches AMD through Send");
            var current=await Direct("GPU status","pc_gpu");
            VerifyControl(current.Contains("Factory tuning ")&&current.Contains("Voltage setting "),
                "driver reports factory state and voltage through Send");
            // No hardware writes. Intercept the user command before the real executor.
            int invoked=0;
            executeTool=(_,_,action,_)=>{
                if(action.Name!="pc_gpu"||action.Field("action")!="set_reset"||action.Field("value")!="factory")
                    throw new PanelError("Unexpected reset target.");
                invoked++;
                return Task.FromResult("Simulated factory reset");
            };
            await Direct("Reset GPU tuning","pc_gpu");
            VerifyControl(invoked==1&&Thread.Request(tools).Count==1,"direct reset recognized once with local results only");
            prefs.YoloMode=false;
            await SendText("/gpu reset");
            VerifyControl(invoked==1&&Thread.Pending?.Field("action")=="set_reset"&&
                Strip.Descendants(view).OfType<TextBlock>().Any(t=>t.Text=="Reset all tuning"),"manual reset displays full scope and waits");
            DeskProbe.Click(view,"Decline");
            VerifyControl(invoked==1&&Thread.Pending==null,"declining the reset makes no call");
            return;
        }
        if(mode=="--benchmark-replay"){
            // Reuse the previous complete JSON. The only real clpeak call
            // in this test is --list-devices. GPU status is read-only.
            var sample=Directory.GetFiles(GpuBenchmark.Folder,"RX6750XT-????????-??????-???.json")
                .OrderDescending(StringComparer.Ordinal).First();
            var saved=GpuBenchmark.Read(sample);
            var folderTest=Directory.CreateTempSubdirectory("Maple-Benchmark-");
            int calls=0;
            try{
                async Task Fake(ProcessStartInfo config,CancellationToken token){
                    var args=config.ArgumentList;
                    if(Path.GetFileName(config.FileName)!="clpeak.exe"||args.Count!=10||
                       !args.Take(9).SequenceEqual(new[]{"--devices","vulkan:0","--single-precision-compute",
                        "--global-memory-bandwidth","--max-time-gpu","150","--warmup","1","--output"}))
                        throw new PanelError("Unexpected benchmark arguments.");
                    token.ThrowIfCancellationRequested();
                    calls++;
                    if(calls==1)await Task.Delay(740,token);
                    File.Copy(sample,args[9]);
                }
                var prior=await Direct("Last GPU benchmark","pc_gpu");
                VerifyControl(prior==saved.Report&&prior.Contains("TFLOPS")&&prior.Contains("GB/s")&&
                    prior.Contains("scalar / 2-wide / 4-wide"),"saved result and widths loaded without running a test");
                var comparison=await Direct("Compare GPU benchmarks","pc_gpu");
                VerifyControl(comparison==GpuBenchmark.Compare(GpuBenchmark.Recent())&&comparison.Contains("by voltage setting")
                    &&DirectCommand.Parse("GPU benchmark history")?.Field("action")=="compare_benchmarks"
                    &&DirectCommand.Parse("don't compare GPU benchmarks")==null,"read-only comparison and command aliases");
                foreach(var hot in new double?[]{null,90,97}){
                    var fields=new Dictionary<string,double>{{"Temperature",40}};
                    if(hot!=null)fields.Add("Hotspot",hot.Value);
                    bool blocked=false;
                    try{GpuMonitor.Parse(fields,100);}catch(PanelError){blocked=true;}
                    VerifyControl(blocked,"reject missing or high hotspot "+hot);
                }
                var idle=new GpuMonitor.Reading(100,30,39,7,300,120,720,11,null,0,3000);
                var busy=new GpuMonitor.Reading(200,40,61,98,2600,2250,1090,174,null,950,3200);
                var trace=new[]{idle,busy,busy with{Ms=300,Temperature=47,Hotspot=62},busy with{Ms=400}};
                var synthetic=saved with{Samples=new GpuBenchmark.Sensors(1135,62,47,4,null,trace)};
                var dropouts=trace.Select(r=>r with{VramMHz=0,FanRpm=0}).ToArray();
                var noClock=synthetic with{Samples=new GpuBenchmark.Sensors(1135,62,47,4,
                    new(1135,2515,2670,2270,15,"fast"),dropouts)};
                VerifyControl(noClock.Report.Contains("VRAM clock  Unavailable")&&
                    noClock.Report.Contains("VRAM limit 2270 MHz fast")&&!noClock.Report.Contains("0 / 0 MHz")&&
                    noClock.Report.Contains("Fan  0 / 0 RPM")&&noClock.Report.Contains("VRAM used")&&
                    noClock.Report.Contains(saved.Score),"zero VRAM clock stays distinct from tuning, bandwidth and zero fan speed");
                var missingView=BenchmarkDetails(noClock);
                VerifyControl(Strip.Descendants(missingView).OfType<TextBlock>().Any(t=>t.Text=="Unavailable")&&
                    Strip.Descendants(missingView).OfType<System.Windows.Shapes.Polyline>().Any(l=>l.Points.Count==0),
                    "missing VRAM clock has a visible label and no false zero line");
                var partialClock=synthetic with{Samples=new GpuBenchmark.Sensors(1135,62,47,4,null,
                    [idle,busy,trace[2] with{VramMHz=null},trace[3] with{VramMHz=0}])};
                VerifyControl(partialClock.Report.Contains("VRAM clock  1185 / 2250 MHz")&&
                    partialClock.Report.Contains("2 of 4 samples")&&synthetic.Report.Contains("VRAM clock  1717.5 / 2250 MHz"),
                    "partial clock trace averages only valid readings and complete traces retain the original values");
                var absent=GpuMonitor.Parse(new(){{"Temperature",42},{"Hotspot",55},{"Fan",0},{"VRAM used",6000}},100);
                VerifyControl(absent.VramMHz==null&&absent.FanRpm==0&&absent.VramMB==6000,"missing clock does not invalidate the other sensors");
                VerifyControl(synthetic.Report.Contains("2600 MHz core")&&synthetic.Report.Contains("1090 mV live")&&
                    synthetic.Report.Contains("174 W GPU")&&synthetic.Report.Contains("1135 mV")&&
                    synthetic.Report.Contains("/ 21 °C")&&!synthetic.Report.Contains("Board power"),
                    "loaded averages exclude idle, live voltage differs from setting, simultaneous thermal delta and optional fields");
                var legacy=synthetic with{Samples=new GpuBenchmark.Sensors(1135,56,37,3)};
                var compare=GpuBenchmark.Compare([synthetic,legacy]);
                VerifyControl(!legacy.Report.Contains("Live voltage")&&compare.Contains("1135 mV  ·  2 runs")&&
                    compare.Contains("Other limits may differ")&&compare.Contains("avg"),"legacy peaks never acquire invented telemetry");
                executeTool=(_,_,proposal,token)=>proposal.Name=="pc_gpu"&&proposal.Field("action")=="benchmark"
                    ?GpuBenchmark.Run(token,Fake,folderTest.FullName):throw new PanelError("Unexpected tool.");
                var text=await Direct("run a pc benchmark","pc_gpu");
                VerifyControl(calls==1&&text.Contains(saved.Score)&&GpuBenchmark.Latest(folderTest.FullName)?.Score==saved.Score,
                    "Send runs the fixed Vulkan command once with replayed data");
                var captured=GpuBenchmark.Latest(folderTest.FullName)!;
                VerifyControl(captured.Samples?.Readings is {Length:>=3} records&&records[^1].Ms>records[0].Ms&&
                    captured.Samples.Hotspot==records.Max(r=>r.Hotspot)&&captured.Samples.Profile!=null&&
                    captured.Report==text,"timed ADLX samples, profile and report survive disk round trip");
                VerifyControl(DirectCommand.Parse("don't run a GPU benchmark")==null&&
                    DirectCommand.Parse("don't benchmark my GPU")==null&&
                    DirectCommand.Parse("GPU benchmark results")?.Field("action")=="last_benchmark"&&
                    DirectCommand.Parse("Can you run a quick GPU benchmark?")?.Field("action")=="benchmark"&&
                    DirectCommand.Parse("show my GPU benchmark results")?.Field("action")=="last_benchmark","command aliases and negative cases");
                foreach(int tab in new[]{0,1}){
                    Hardware(tab);
                    await DeskProbe.Until(()=>Strip.Descendants(view).OfType<TextBlock>().Any(t=>t.Text==saved.Score));
                    view.UpdateLayout();
                    DeskProbe.Click(view,"Metrics");
                    DeskProbe.Click(view,"Compare runs");
                    view.UpdateLayout();
                    var labels=Strip.Descendants(view).OfType<TextBlock>().Select(t=>t.Text).ToList();
                    VerifyControl(labels.Any(t=>t.Contains("scalar / 2-wide"))&&labels.Contains(comparison),
                        "expanded metrics and comparison visible on hardware tab "+tab);
                    DeskProbe.Click(view,"Run benchmark");
                    await DeskProbe.Until(()=>running==null,35);
                    VerifyControl(calls==tab+2&&Thread.Messages.Last().content.Contains(saved.Score),"hardware button tab "+tab+" with replayed data");
                }
                VerifyControl(Thread.Request(tools).Count==1,"benchmark results stay out of model history");
                bool invalid=false;
                try{
                    await GpuBenchmark.Run(default,(config,_)=>{
                        var json=JsonNode.Parse(File.ReadAllText(sample))!;
                        json["devices"]![0]!["tests"]![1]!["metrics"]!.AsArray().RemoveAt(0);
                        File.WriteAllText(config.ArgumentList.Last(),json.ToJsonString());
                        return Task.CompletedTask;
                    },folderTest.FullName);
                }catch(PanelError e){invalid=e.Message.Contains("complete FP32");}
                VerifyControl(invalid&&GpuBenchmark.Latest(folderTest.FullName)?.Score==saved.Score,"incomplete data rejected, valid score retained");
                using var cancel=new CancellationTokenSource();
                bool stopped=false;
                try{
                    await GpuBenchmark.Run(cancel.Token,(_,token)=>{
                        cancel.Cancel();
                        return Task.Delay(Timeout.Infinite,token);
                    },folderTest.FullName);
                }catch(OperationCanceledException){stopped=true;}
                VerifyControl(stopped&&GpuBenchmark.Latest(folderTest.FullName)?.Score==saved.Score,"cancellation preserves previous result");
            }finally{
                foreach(var fileTest in folderTest.GetFiles("RX6750XT-*.json"))fileTest.Delete();
                folderTest.Delete();
            }
            return;
        }
        if(mode=="--spotify-mixer"){
            string current=await Direct("Spotify volume","pc_audio");
            Console.WriteLine(current);
            await TestMixer();return;
        }
        if(mode=="--test-pc-spotify-one-point"){
            var players=JsonNode.Parse(await Direct("Spotify devices","spotify_devices"))!.AsArray();
            var activePc=players.SingleOrDefault(x=>x?["is_active"]?.GetValue<bool>()==true);
            if(activePc?["device_type"]?.ToString()!="computer")throw new PanelError("No active PC. Skipped.");
            var before=Speaker.Mixer("Spotify");
            if(before.Level!=100||before.Muted)throw new PanelError("PC mixer state changed. Skipped.");
            try{
                string reply=await Direct("Set Spotify mixer to 99%","pc_audio");
                VerifyControl(Speaker.Mixer("Spotify")==(99,false)&&reply.Contains("99%"),"Spotify Windows mixer 100% to 99% through chat and independent read");
            }finally{
                Speaker.Mixer("Spotify",before.Level);
                VerifyControl(Speaker.Mixer("Spotify")==before,"Spotify Windows mixer restored to 100%, mute state unchanged");
            }
            return;
        }
        VerifyControl(DirectCommand.Parse("play Selkies on Spotify")?.Field("query")=="Selkies"&&
            DirectCommand.Parse("Pause Spotify")?.Field("action")=="pause"&&DirectCommand.Parse("Resume Spotify")?.Field("action")=="resume"&&
            DirectCommand.Parse("Skip Spotify")?.Field("action")=="next"&&DirectCommand.Parse("Set Spotify volume to 34%")?.Field("level")=="34"&&
            DirectCommand.Parse("Please check my GPU clock")?.Name=="pc_gpu"&&DirectCommand.Parse("set max GPU clock to 2400 MHz")?.Field("mhz")=="2400"&&
            DirectCommand.Parse("Do not pause Spotify")==null&&DirectCommand.Parse("set max clock to 2400 MHz")==null&&
            DirectCommand.Parse("what should I set my GPU to?")==null,"natural command routing and negative cases");
        string block="~~~maple_tool\n{\"name\":\"spotify_playback\",\"arguments\":{\"action\":\"pause\"}}\n~~~";
        VerifyControl(Proposal.Parse(block,tools).Action?.Name=="spotify_playback"&&
            Proposal.Parse(block.Replace("spotify_playback","pc_copy"),tools).Action==null&&
            Proposal.Parse(block.Replace("action","__proto__"),tools).Action==null,"action accepted only by named tools with that parameter");
        int writes=0;
        var song=await SpotifyLink.Dispatch(DirectCommand.Parse("Play Selkies on Spotify")!, (name,args)=>{
            if(name=="search")return Task.FromResult("""[{"uri":"spotify:track:TestOnly"}]""");
            if(name!="playback"||args["uri"]?.ToString()!="spotify:track:TestOnly")throw new InvalidDataException();
            writes++;return Task.FromResult("""{"verified":true}""");
        });
        VerifyControl(writes==1&&song.Contains("verified"),"search resolves a real result URI before a single simulated play");
        bool unverified=false;
        try{await SpotifyLink.Dispatch(DirectCommand.Parse("Pause Spotify")!,(_,_)=>Task.FromResult("{}"));}
        catch(PanelError){unverified=true;}
        VerifyControl(unverified,"empty playback reply cannot claim success");
        bool rounded=false;
        try{await SpotifyLink.Dispatch(DirectCommand.Parse("Set Spotify volume to 99%")!,
            (_,_)=>Task.FromResult("""{"verified_after_write":true,"actual_volume":100}"""));}
        catch(PanelError e){rounded=e.Message.Contains("reported 100%");}
        VerifyControl(rounded,"a rounded volume reply reports the observed value instead of success");
        string ps=await Direct("/ps Write-Output 'Maple ✓'","pc_powershell");
        VerifyControl(ps=="Maple ✓","local PowerShell UTF-8 reply through Send");
        var folder=Directory.CreateTempSubdirectory("MaplePC-");
        string file=Path.Combine(folder.FullName,"probe.txt");
        try{
            var data=await PcControl.PowerShell(new("pc_powershell",new(){["directory"]=folder.FullName,["command"]="Set-Content -LiteralPath .\\probe.txt -Value 'maple'; Get-Content -LiteralPath .\\probe.txt"}),default);
            VerifyControl(data=="maple"&&File.ReadAllText(file).Trim()=="maple","write and read isolated test file as Windows user");
        }finally{if(File.Exists(file))File.Delete(file);folder.Delete();}
        bool failed=false;
        try{await PcControl.PowerShell(new("pc_powershell",new(){["command"]="throw 'fixture error'"}),default);}
        catch(PanelError){failed=true;}
        VerifyControl(failed,"PowerShell errors reported");
        using(var cancel=new CancellationTokenSource(600)){
            bool cancelled=false;
            try{await PcControl.PowerShell(new("pc_powershell",new(){["command"]="Start-Sleep -Seconds 20"}),cancel.Token);}
            catch(OperationCanceledException){cancelled=true;}
            VerifyControl(cancelled,"cancellation stops a Windows command");
        }
        VerifyControl((await Direct("Windows volume","pc_audio")).Contains("Windows output"),"Core Audio speaker level read");
        VerifyControl((await Direct("List windows","pc_window")).Contains("PID"),"native window discovery");
        var test=new Window{Title="Maple window control test",ShowActivated=false,Opacity=0,Left=-26000,Top=-26000,Width=260,Height=140};
        test.Show();
        try{
            foreach(string op in new[]{"minimize","maximize","restore"}){
                var state=await PcControl.WindowAction(new("pc_window",new(){["action"]=op,["pid"]=Environment.ProcessId}),default);
                VerifyControl(state.Contains("Verified"),op+" own window");
            }
        }finally{test.Close();}
        string gpu=await Direct("GPU clocks","pc_gpu");
        VerifyControl(gpu.Contains("6750 XT")&&gpu.Contains("Maximum setting"),"actual AMD driver, clock limits and current clock");
        string valid=await Direct("check max GPU clock 2614 MHz","pc_gpu");
        VerifyControl(valid.Contains("Validated")&&valid.Contains("No change"),"driver range validation without clock write");
        bool rejected=false;
        try{await PcControl.Gpu(new("pc_gpu",new(){["action"]="check_max",["mhz"]=9999}),default);}
        catch(PanelError e){rejected=e.Message.Contains("Outside");}
        VerifyControl(rejected,"out-of-range clock rejected");
        VerifyControl(DirectCommand.Parse("Set GPU voltage to 1100 mV")?.Field("action")=="set_voltage"&&
            DirectCommand.Parse("check VRAM clock 2248MHz")?.Field("mhz")=="2248"&&
            DirectCommand.Parse("set GPU power limit to -2%")?.Field("value")=="-2"&&
            DirectCommand.Parse("Set VRAM timing to fast")?.Field("action")=="set_timing"&&
            DirectCommand.Parse("/gpu set fan 30:35,50:44,65:53,80:62,89:83")?.Field("action")=="set_fan"&&
            DirectCommand.Parse("open Ryzen Master")?.Name=="pc_ram"&&
            !Tuning.Requested("check VRAM clock 2248 MHz",Tuning.Command("vram","2248",true)),
            "AMD and RAM commands map correctly, a check cannot authorize a write");
        var validRam=await Direct("check VRAM clock 2248 MHz","pc_gpu");
        var validTiming=await Direct("/gpu check timing fast","pc_gpu");
        VerifyControl(validRam.Contains("Validated vram")&&validTiming.Contains("Validated timing")&&
            validTiming.Contains("No change"),"VRAM and timing validated through the actual chat without applying");
        var ram=await Direct("System RAM","pc_ram");
        VerifyControl(ram.Contains("DDR4")&&ram.Contains("MT/s")&&File.Exists(PcControl.RyzenMaster),"system memory configuration and installed Ryzen Master");
        var devices=JsonNode.Parse(await Direct("Spotify devices","spotify_devices"))!.AsArray();
        VerifyControl(devices.Any(d=>d?["device_type"]?.ToString()=="computer"),"OpenCode Spotify MCP sees a computer");
        var now=JsonNode.Parse(await Direct("What's playing on Spotify?","spotify_now_playing"));
        VerifyControl(now?["currently_playing"]?["uri"]!=null,"Spotify playback state via chat");
        var songs=JsonNode.Parse(await SpotifyLink.Run(new("spotify_search",new(){["query"]="Selkies Between The Buried And Me",["limit"]=2}),default));
        VerifyControl(songs is JsonArray {Count:>0}&&songs[0]?["uri"]?.ToString().StartsWith("spotify:track:")==true,"live Spotify catalog lookup");
        VerifyControl(Thread.Request(tools).Count==1,"direct commands and their local results stay out of model history");
        VerifyControl(!Transcript.Export(active,Thread,true).Contains("Write-Output")&&
            !Transcript.Export(active,Thread,false).Contains("DDR4"),"local command text and results stay out of shared exports");
        bool Has(string title)=>Strip.Descendants(view).OfType<TextBlock>().Any(t=>t.Text.Contains(title,StringComparison.Ordinal));
        void TapProbe(string title){DeskProbe.Click(view,title);view.UpdateLayout();}
        TapProbe("Review a computer action");TapProbe("Hardware tuning");
        await DeskProbe.Until(()=>Has("Maximum core"));
        TapProbe("VRAM + fan");
        await DeskProbe.Until(()=>Has("Maximum VRAM clock"));
        TapProbe("fast");TapProbe("Check VRAM timing");
        await DeskProbe.Until(()=>Has("Accepted by driver checks."));
        VerifyControl(Has("Fan curve")&&Has("Zero RPM"),"live Radeon and VRAM tabs, check fast timing without applying");
        TapProbe("System RAM");
        await DeskProbe.Until(()=>Has("Installed memory"));
        VerifyControl(Has("DDR4")&&Has("Open Ryzen Master"),"live RAM tab, module readings and Ryzen Master entry point");
        TapProbe("Back");
    }
    static async Task TestMixer(){
        // Silent PCM audio owned by the test process. Never touch the user's
        // music session, master volume, playback queue or mute switch.
        using var wave=new MemoryStream();
        using(var w=new BinaryWriter(wave,System.Text.Encoding.ASCII,true)){
            w.Write("RIFF"u8);w.Write(32036);w.Write("WAVEfmt "u8);w.Write(16);
            w.Write((short)1);w.Write((short)1);w.Write(16000);w.Write(32000);
            w.Write((short)2);w.Write((short)16);w.Write("data"u8);w.Write(32000);w.Write(new byte[32000]);
        }
        wave.Position=0;
        using var silent=new System.Media.SoundPlayer(wave);
        silent.PlayLooping();
        try{
            await Task.Delay(700);
            string name=Process.GetCurrentProcess().ProcessName;
            var before=Speaker.Mixer(name);
            int target=before.Level>=3?before.Level-3:before.Level+3;
            try{
                var result=Speaker.Run(new("pc_audio",new(){["action"]="volume",["app"]=name,["level"]=target}));
                if(Speaker.Mixer(name)!=(target,before.Muted))throw new PanelError("Isolated mixer verification failed");
                Console.WriteLine($"PASS silent test session {before.Level}% to {target}%, verified independently.");
            }finally{
                Speaker.Mixer(name,before.Level);
                if(Speaker.Mixer(name)!=before)throw new PanelError("Isolated mixer restoration failed");
                Console.WriteLine("PASS silent session restored without modifying Spotify.");
            }
        }finally{silent.Stop();}
    }
}
