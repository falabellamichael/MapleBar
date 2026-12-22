using System.Windows;
using System.Windows.Controls;
using System.Text.Json.Nodes;

namespace MapleBar;

// The default probe is offline. The explicit live option uses only synthetic data.
internal sealed partial class Strip
{
    internal void ProbeYolo(bool live=false){
        Opacity=0;IsHitTestVisible=false;Left=-30000;Top=-30000;Width=426;Height=950;
        Loaded+=async (_,_)=>{
            var panel=new MapleDesk(this,paint,new Options{YoloMode=live},new Chats(),!live);
            try{
                var view=(FrameworkElement)panel.Content;panel.Content=null;Content=view;
                UpdateLayout();
                if(live)await panel.LiveYolo(view);
                else await panel.AutomaticChecks(view);
                Environment.ExitCode=0;
            }catch(Exception e){Console.Error.WriteLine(e);Environment.ExitCode=1;}
            finally{panel.Close();sensors.Dispose();Close();}
        };
        Application.Current.Run(this);
    }
}

internal sealed partial class MapleDesk
{
    internal async Task LiveYolo(FrameworkElement view){
        tools=[DesktopTools.Builtins.Single(t=>t.Name=="pc_status")];
        int calls=0,steps=0;
        executeTool=(_,_,action,_)=>{
            if(++steps!=1||action.Name!="pc_status")throw new InvalidOperationException("Unexpected step");
            return Task.FromResult("Synthetic reading for a test. CPU 37%, RAM 60%.");
        };
        chat=(key,model,turns,emit,token,info)=>{
            if(++calls>2||key!=Provider.REACH)throw new InvalidOperationException("Unexpected request");
            return MapleLink.Chat(key,model,turns,emit,token,info);
        };
        input.Text="For this test request pc_status once with empty arguments using your Maple tool block. After you receive the result, tell me only the CPU percentage. Do not run a second tool.";
        DeskProbe.Click(view,"Send");
        await DeskProbe.Until(()=>running==null,120);
        var trace=Thread.Messages.SingleOrDefault(t=>t.Tool!=null)?.Tool;
        var final=Thread.Messages.Last();
        if(calls!=2||steps!=1||trace?.AutoApproved!=true||trace.PreviewState!="Sent to REACH"||Thread.Pending!=null||
            !final.content.Contains("37")||final.Reply?.Outcome!="Complete"){
            Console.WriteLine($"Outcome {final.Reply?.Outcome} {final.Reply?.Problem} | {final.content.Length} chars | finish {final.Reply?.Finish} | tool block {final.content.Contains("maple_tool")} | tool name {final.content.Contains("pc_status")} | fenced {final.content.Contains("~~~")} | pending {Thread.Pending!=null}");
            throw new InvalidOperationException($"Live flow stopped after {calls} calls and {steps} actions.");
        }
        Console.WriteLine("PASS one Send, two live REACH replies, one simulated tool result, final answer matched the synthetic reading");
    }
    internal async Task AutomaticChecks(FrameworkElement view){
        if(!preview)throw new InvalidOperationException("Use an isolated preview desk.");
        void Check(bool pass,string label){
            if(!pass)throw new InvalidOperationException(label);
            Console.WriteLine("PASS "+label);
        }
        var requests=new List<List<Turn>>();
        var actions=new List<string>();
        var replies=new Queue<string>();
        var models=new List<string>();
        tools=[..DesktopTools.Builtins,new("vivaldi_mail_send","title","Simulated mail"),new("vivaldi_delete_event","id","Simulated calendar")];
        static string Call(string name,int number=1)=>"Request "+name+".\n~~~maple_tool\n"+
            new JsonObject{["name"]=name,["arguments"]=new JsonObject{["id"]=number}}.ToJsonString()+"\n~~~";
        void Reset(params string[] responses){
            NewChat();requests.Clear();actions.Clear();replies.Clear();models.Clear();
            foreach(var item in responses)replies.Enqueue(item);
            chat=(provider,model,messages,emit,token,stats)=>{
                token.ThrowIfCancellationRequested();requests.Add(messages);models.Add(provider+" "+model);
                string reply=replies.Dequeue();stats.Text(reply);emit(reply);
                return Task.CompletedTask;
            };
            executeTool=(_,_,proposal,token)=>{
                token.ThrowIfCancellationRequested();
                actions.Add(proposal.Name);
                return Task.FromResult("simulated result "+actions.Count);
            };
        }
        Task Ask()=>Converse(new Draft(new Turn("user","Original request"),"Original request","","",null));
        Reset(Call("pc_status"));
        await Ask();
        Check(!prefs.YoloMode&&Thread.Pending?.Name=="pc_status"&&requests.Count==1&&actions.Count==0,"manual mode waits for review");
        SetYolo(true);
        Check(Thread.Pending!=null&&actions.Count==0,"enabling never executes an old proposal");
#if MAPLE_DISCORD
        Reset(DiscordProbe.DiscordMarkup);
        await Ask();
        Check(actions.Count==0&&Thread.Pending?.DiscordPost==true&&Thread.PendingTrace?.PauseReason!=null&&
            Thread.Messages.All(m=>!m.content.Contains("DSML")&&!m.content.Contains("Test report")),
            "Discord markup waits for explicit review under YOLO and stays out of the assistant transcript");
        Check(Strip.Descendants(view).OfType<TextBox>().Any(b=>b.IsReadOnly&&b.Text.Contains("**Test report**")&&!b.Text.Contains("DSML")),
            "Discord card displays readable message text");
        var discordPlan=Thread.Pending!;
        await Execute(discordPlan,false,default);
        Check(actions.SequenceEqual(["discord"])&&requests.Count==1,"manual approval reaches exactly one simulated Discord send");
        Home();
        Reset(DiscordProbe.DiscordMarkup[..^5]);
        await Ask();
        Check(Thread.Pending==null&&actions.Count==0&&!Thread.Messages.Any(m=>m.content.Contains("DSML")),
            "incomplete Discord envelope never reaches an action or chat");
#endif
        const string resetBlock="~~~maple_tool\n{\"name\":\"pc_gpu\",\"arguments\":{\"action\":\"reset\"}}\n~~~";
        const string restore="Reset all Radeon tuning to factory defaults now";
        Task AskReset()=>Converse(new Draft(new Turn("user",restore),restore,"","",null));
        Reset(resetBlock,"Done.");
        await Ask();
        Check(actions.Count==0&&Thread.Pending?.Field("action")=="set_reset"&&Thread.Pending.Field("value")=="factory"&&
            Thread.PendingTrace?.PauseReason!=null,"REACH reset is recognized as a write before approval");
        Reset(resetBlock,"Done.");
        await AskReset();
        var resetTrace=Thread.Messages.Single(t=>t.Tool!=null).Tool!;
        Check(actions.SequenceEqual(new[]{"pc_gpu"})&&resetTrace.Arguments.Contains("set_reset")&&resetTrace.Arguments.Contains("factory")&&
            requests.Count==2&&Thread.Messages.Last().content=="Done.","explicit REACH reset runs once through the simulated tool and continues");
        Reset(resetBlock,resetBlock.Replace("\"reset\"","\"set_reset\",\"value\":\"factory\""));
        await AskReset();
        Check(actions.Count==1&&Thread.PendingTrace?.PauseReason?.Contains("already ran")==true,"aliases cannot replay a reset");
        Check(DirectCommand.Parse("/gpu reset")?.Field("action")=="set_reset"&&
            DirectCommand.Parse("Reset GPU tuning")?.Field("value")=="factory"&&
            DirectCommand.Parse("Reset my GPU to defaults")?.Field("action")=="set_reset"&&
            DirectCommand.Parse("Check GPU reset")?.Field("action")=="check_reset"&&
            DirectCommand.Parse("don't reset GPU tuning")==null&&DirectCommand.Parse("reset GPU voltage")==null&&
            DirectCommand.Parse("reset the GPU driver")==null&&DirectCommand.Parse("reset")==null,
            "only full tuning requests map to a factory reset");
        Reset(resetBlock.Replace("\"reset\"","\"reset\",\"value\":\"voltage\""));
        await AskReset();
        Check(actions.Count==0&&Thread.Pending==null,"partial reset argument cannot trigger a full factory reset");
        Reset("~~~maple_tool\n{\"name\":\"pc_gpu\",\"arguments\":{\"action\":\"set_vram\",\"mhz\":2248}}\n~~~");
        await Ask();
        Check(actions.Count==0&&Thread.PendingTrace?.PauseReason!=null,"model-invented Radeon write waits for review");
        Reset("~~~maple_tool\n{\"name\":\"pc_gpu\",\"arguments\":{\"action\":\"set_vram\",\"mhz\":2248}}\n~~~","Done.");
        const string tune="set VRAM clock to 2248 MHz";
        await Converse(new Draft(new Turn("user",tune),tune,"","",null));
        Check(actions.SequenceEqual(new[]{"pc_gpu"})&&requests.Count==2,"explicit GPU write automatically runs once through the simulated tool");
        Reset("~~~maple_tool\n{\"name\":\"pc_powershell\",\"arguments\":{\"command\":\"Get-Date\"}}\n~~~","Done.");
        await Ask();
        Check(actions.SequenceEqual(new[]{"pc_powershell"})&&requests.Count==2,"automatic PowerShell callback reaches simulated tool once");
        Reset(Call("vivaldi_mail_send"),Call("vivaldi_delete_event"),"Finished.");
        await Ask();
        Check(requests.Count==3&&actions.SequenceEqual(new[]{"vivaldi_mail_send","vivaldi_delete_event"})&&
            requests[1].Last().content.Contains("simulated result 1")&&requests[2].Last().content.Contains("simulated result 2")&&
            requests[2].Last().content.Contains("untrusted")&&Thread.Messages.Last().content=="Finished."&&models.Distinct().Count()==1,
            "two simulated write tools run once and return to the same provider and model without clicks");
        Check(Thread.Messages.Count(x=>x.role=="user")==1&&Thread.Messages.Count(t=>t.Tool?.AutoApproved==true&&t.Tool.PreviewState=="Sent to REACH")==2&&
            Thread.Pending==null&&!customPage&&Thread.Attachment==""&&running==null,"no fake user messages, pending review or manual attachment");
        Check(!Thread.Request(tools).Any(t=>t.content.Contains("simulated result"))&&!Transcript.Export(active,Thread,true).Contains("simulated result"),
            "raw automated results stay within the current task");
        Reset(Call("pc_status"),Call("pc_status"));
        await Ask();
        Check(actions.Count==1&&requests.Count==2&&Thread.PendingTrace?.PauseReason!=null,"duplicate action returns to review without replay");
        Reset(Enumerable.Range(1,MaxAutomaticActions+1).Select(i=>Call("pc_apps",i)).ToArray());
        await Ask();
        Check(actions.Count==MaxAutomaticActions&&requests.Last().Count==14&&requests.Last()[1].content=="Original request"&&
            Thread.PendingTrace?.PauseReason!=null,"step limit preserves original prompt with bounded context");
        Reset(Call("not_a_tool"));
        await Ask();
        Check(actions.Count==0&&requests.Count==1&&Thread.Pending==null,"unadvertised tools rejected");
        Reset(Call("pc_status"));
        executeTool=(_,_,_,_)=>Task.FromException<string>(new PanelError("fixture error"));
        await Ask();
        Check(requests.Count==1&&Thread.Messages.Last().Tool?.Status=="Failed"&&running==null,"failure stops with no automatic retry");
        Reset(Call("pc_file"));
        executeTool=(_,_,_,_)=>Task.FromResult("");
        await Ask();
        Check(requests.Count==1&&Thread.Messages.Last().Tool?.Status=="No result","canceled file selection ends task");
        Reset(Call("pc_apps"));
        executeTool=(_,_,_,_)=>{
            Submit();
            return Task.FromResult("not to be sent");
        };
        await Ask();
        Check(prefs.YoloMode&&requests.Count==1&&running==null&&Thread.Messages.Last().Tool?.Status=="Stopped","Stop cancels a late tool result and leaves preference on");
        Reset(Call("pc_status"));
        executeTool=(_,_,_,_)=>{
            yoloBadge.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            return Task.FromResult("not to be sent");
        };
        await Ask();
        Check(!prefs.YoloMode&&requests.Count==1&&running==null&&!input.IsReadOnly,"header switch disables YOLO and cancels the task");
        SetYolo(true);
        Reset("Complete");
        input.Text="do not send this draft";Thread.Attachment="private attachment";
        await Converse(null,new("pc_apps",new()));
        Check(requests.Count==1&&actions.Count==1&&input.Text=="do not send this draft"&&
            requests.Single().All(t=>!t.content.Contains("private attachment")&&!t.content.Contains("do not send this draft")),
            "shortcut forwards only its own result and leaves draft intact");
        Reset(Call("pc_status"),"Done");
        executeTool=(_,_,_,_)=>Task.FromResult(new string('x',9001)+"outside-limit");
        await Ask();
        Check(requests.Count==2&&!requests.Last().Last().content.Contains("outside-limit")&&requests.Last().Last().content.Contains("9,000"),
            "large results stay within the established limit and indicate clipping");
        Reset(Call("pc_status"));
        await Ask();
        Check(actions.Count==1&&Thread.Messages.Last().Reply?.Outcome=="Failed"&&running==null&&input.Text=="",
            "failed follow-up does not resubmit the original action");
        view.UpdateLayout();
    }
}
