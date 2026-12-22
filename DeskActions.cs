using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static MapleBar.MapleControls;
using static MapleBar.Ui;

namespace MapleBar;

internal sealed partial class MapleDesk
{
    void UpdateAttachment(){
        attachment.Child=null;
        if(Thread.Attachment=="")return;
        var name=Text(Thread.Label+" · "+Thread.Attachment.Length+" chars",p.Accent,11,true);
        attachment.Child=Line(WithIcon(new ChatIcon(Lucide.Paperclip,p.Accent,14),name),
            Tap(p,"View",()=>Preview(Thread.Label,Thread.Attachment,Thread.AttachedTrace),icon:Lucide.Eye),
            IconButton(p,Lucide.X,"Remove attachment",()=>{Detach();Home();}));
    }
    void Detach(){
        if(Thread.AttachedTrace is ToolTrace trace)trace.PreviewState="Local only";
        Thread.AttachedTrace=null;Thread.Attachment=Thread.Label="";
    }
    ToolTrace Record(ThreadState thread,Proposal proposal,string origin){
        var trace=new ToolTrace(proposal,FindCommandSpec(proposal.Name),origin);
        thread.Messages.Add(new Turn("tool",""){Tool=trace,At=trace.Proposed,Include=false});
        return trace;
    }
    void Propose(ThreadState thread,Proposal proposal,string origin){
        thread.Pending=proposal;thread.PendingTrace=Record(thread,proposal,origin);
    }
    void ReviewLocal(Proposal proposal)
    {
        if(running!=null||Thread.Pending!=null)return;
        if(prefs.YoloMode){ShortcutTask(proposal);return;}
        Propose(Thread,proposal,"You");Home();
    }
    Func<Proposal,CancellationToken,Task<Proposal>>? resolvePost=null;
    async Task RunDirect(Proposal proposal,string origin="You",bool confirm=false){
        if(running!=null||dialog||Thread.Pending!=null||preview)return;
        if(proposal.DiscordPost){
            using var lookup=CancellationTokenSource.CreateLinkedTokenSource(life.Token);
            running=lookup;SetBusy(true);
            try{
                proposal=await (resolvePost??bar.Discord.ResolvePost)(proposal,lookup.Token);
                lookup.Token.ThrowIfCancellationRequested();
                confirm=true;
            }catch(Exception ex){
                if(!life.IsCancellationRequested){Home();Error(MapleLink.Problem(ex));}
                return;
            }finally{running=null;SetBusy(false);}
        }
        if(!prefs.YoloMode||confirm){Propose(Thread,proposal,origin);Home();State("Review");return;}
        using var stop=CancellationTokenSource.CreateLinkedTokenSource(life.Token);
        running=stop;SetBusy(true);
        try{
            var trace=await Execute(proposal,true,stop.Token,origin);
            if(trace?.Result==null||stop.IsCancellationRequested)return;
            trace.PreviewState="Local only";
            Thread.Messages.Add(new Turn("local",DirectCommand.Describe(proposal,trace.Result)){Include=false,LocalOnly=true});
            Home();
        }catch(Exception e){if(!life.IsCancellationRequested)Error(MapleLink.Problem(e));}
        finally{running=null;SetBusy(false);}
    }
    async void ShortcutTask(Proposal proposal)
    {
        if(running!=null||Thread.Pending!=null||dialog||preview)return;
        if(!prefs.YoloMode){Perform(proposal);return;}
        if(active==Provider.Cohere&&!MapleLink.HasCohere){Connections();return;}
        await Converse(null,proposal);
    }
    void Review(Proposal proposal)
    {
        var spec=FindCommandSpec(proposal.Name);
        var trace=Thread.PendingTrace;
        var action=Line(WithIcon(new ChatIcon(Lucide.ShieldCheck,p.Accent),Text("Review action",p.Accent,12,true)),
            Text($"{trace?.Origin}   ·   {trace?.Proposed:HH:mm:ss}",p.Soft,11));
        bool post=proposal.DiscordPost;
        bool unresolved=post&&string.IsNullOrEmpty(proposal.Destination);
        var title=post?(unresolved?"Discord channel unavailable":proposal.Destination??"Discord · "+proposal.Field("channel")):
            proposal.Name.Replace('_',' ');
        var name=Copy(title,p.Text,15,true);
        name.Margin=new Thickness(0,6,0,3);
        var summary=Copy(spec?.Summary??"Reconnect the bridge to use this tool.",p.Soft);
        if(trace?.PauseReason!=null)summary.Text=trace.PauseReason+"\n"+summary.Text;
        if(post)summary.Text=unresolved?"Maple couldn’t verify this channel. Copy the draft before declining.":
            "Channel "+proposal.Field("channel")+" · Visible to people with access to this channel.";
        var json=post?Readable(proposal.Field("content"),"Discord message draft"):Readable(proposal.Review,"Proposed arguments",true);
        json.Margin=new Thickness(0,10,0,10);
        var controls=Row();
        string verb=proposal.Name switch{
            "vivaldi_mail_send" or "vivaldi_mail_send_draft"=>"Send email",
            "vivaldi_mail_forward"=>"Forward email","vivaldi_mail_reply"=>"Reply by email",
            "vivaldi_create_event"=>"Create event","vivaldi_delete_event"=>"Delete event",
            "vivaldi_update_event"=>"Update event","pc_note" or "pc_event"=>"Open editor",
            "pc_powershell"=>"Run PowerShell","spotify_playback"=>"Run Spotify",
            "discord" when proposal.Field("action")=="send"=>"Post to Discord",
            "pc_gpu" when proposal.Field("action")=="set_reset"=>"Reset all tuning",
            "pc_gpu" when proposal.Field("action").StartsWith("set_")=>"Apply tuning",
            "pc_gpu" when proposal.Field("action")=="benchmark"=>"Run benchmark",
            _ when proposal.Name.Contains("delete")=>"Delete",
            _=>"Run on PC"
        };
        var symbol=verb switch{
            "Send email" or "Post to Discord"=>Lucide.Send,"Forward email"=>Lucide.Forward,"Reply by email"=>Lucide.Reply,
            "Create event"=>Lucide.CalendarPlus,"Delete event" or "Delete"=>Lucide.Trash,
            "Update event" or "Open editor"=>Lucide.SquarePen,"Reset all tuning"=>Lucide.RotateCcw,
            "Run benchmark"=>Lucide.Gauge,"Run PowerShell"=>Lucide.Terminal,_=>Lucide.Play
        };
        var accept=Tap(p,verb,()=>Perform(proposal),true,icon:symbol);
        accept.IsEnabled=spec!=null&&!unresolved;controls.Children.Add(accept);
        controls.Children.Add(Tap(p,"Decline",()=>{
            if(running!=null||Thread.Pending!=proposal)return;
            trace?.End("Declined");Thread.Pending=null;Thread.PendingTrace=null;Home();State("Declined");
        },icon:Lucide.X));
        if(trace!=null)controls.Children.Add(IconButton(p,Lucide.Copy,"Copy details",()=>Put(Transcript.Json(trace))));
        var card=Frame(p,Group(action,name,summary,json,controls),14);
        card.Margin=new Thickness(1,10,1,4);transcript.Children.Add(card);
    }
    Func<Window,Strip,Proposal,CancellationToken,Task<string>> executeTool=DesktopTools.Run;
    async void Perform(Proposal proposal)
    {
        if(running!=null||preview||dialog)return;
        if(Thread.Pending!=null&&!ReferenceEquals(Thread.Pending,proposal))return;
        using var stop=CancellationTokenSource.CreateLinkedTokenSource(life.Token);
        running=stop;SetBusy(true);
        try{await Execute(proposal,false,stop.Token);}
        finally{running=null;SetBusy(false);}
    }
    async Task<ToolTrace?> Execute(Proposal proposal,bool automatic,CancellationToken token,string origin="You")
    {
        if(token.IsCancellationRequested||automatic&&!prefs.YoloMode)return null;
        if(FindCommandSpec(proposal.Name)==null){Error("Refresh the bridge in Connections to use this action.");return null;}
        var trace=Thread.PendingTrace??Record(Thread,proposal,origin);
        Thread.Pending=null;Thread.PendingTrace=null;trace.Begin(automatic);Home();
        using var stop=CancellationTokenSource.CreateLinkedTokenSource(token);
        stop.CancelAfter(TimeSpan.FromMinutes(2));dialog=true;
        State("Working");
        bool inbox=trace.Origin=="You"&&proposal.Name is "vivaldi_mail_list_messages" or "vivaldi_mail_search_server";
        try{
            var result=await executeTool(this,bar,proposal,stop.Token);
            stop.Token.ThrowIfCancellationRequested();
            if(inbox)result=NemotronSession.InboxResult(proposal,result);
            trace.End(string.IsNullOrEmpty(result)?"No result":
                proposal.Name is "pc_note" or "pc_event"?"Editor opened":"Completed",result);
            if(life.IsCancellationRequested)return null;
            Home();
            if(!automatic&&trace.Result!=null){
                var name=proposal.Name.Replace('_',' ');
                Preview(name,result,trace);
            }
            State(trace.Result!=null?"Ready":"No result");
            return trace.Result!=null?trace:null;
        }catch(Exception ex){
            trace.End(stop.IsCancellationRequested?"Stopped":"Failed",problem:MapleLink.Problem(ex)+(inbox?"":" Check the outcome before repeating a change."));
            if(!life.IsCancellationRequested){Home();State(trace.Status,true);}
            if(inbox&&!life.IsCancellationRequested&&!stop.IsCancellationRequested)Error("Inbox review failed. "+trace.Problem);
            return null;
        }finally{dialog=false;}
    }
    void Preview(string label,string text,ToolTrace? trace=null)
    {
        var page=PageView("Local preview");
        var cap=Text(label,p.Accent,12,true);page.Children.Add(cap);
        bool clipped=text.Length>9000;
        string visible=clipped?text[..9000]:text;
        var help=Copy((clipped?"Only the first 9,000 characters are shown. ":"")+
            "Review for private information. Only Send shares the attached text with "+active+".",p.Soft);
        help.Margin=new Thickness(0,7,0,12);page.Children.Add(help);
        var value=Field(p,"Preview",true,9000);value.Text=visible;
        value.IsReadOnly=true;value.FontSize=13;
        var action=Tap(p,"Attach to message",()=>{
            Detach();Thread.AttachedTrace=trace;
            if(trace!=null)trace.PreviewState="Attached";
            Thread.Attachment=visible;Thread.Label=label;Home();
        },true,icon:Lucide.Paperclip);
        var bottom=Line(Tap(p,"Copy result",()=>Put(visible),icon:Lucide.Copy),Tap(p,"Discard",()=>{
            if(trace!=null){
                if(Thread.AttachedTrace==trace)Detach();
                trace.PreviewState="Discarded";trace.Result=null;
            }
            Home();
        },icon:Lucide.Trash),action);bottom.Margin=new Thickness(0,10,0,3);
        var panel=new DockPanel();
        DockPanel.SetDock(page,Dock.Top);DockPanel.SetDock(bottom,Dock.Bottom);
        panel.Children.Add(page);panel.Children.Add(bottom);
        panel.Children.Add(Frame(p,value,10));ContentView(panel,true);
    }
}
