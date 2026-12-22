using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static MapleBar.MapleControls;
using static MapleBar.Ui;

namespace MapleBar;

internal sealed partial class MapleDesk
{
    readonly Border chatBar=new();
    // Render checks use a private sink so tests never replace the user's clipboard.
    string? previewCopy;
    void Put(string value){
        if(string.IsNullOrEmpty(value))return;
        try{
            if(preview)previewCopy=value;
            else Clipboard.SetText(value);
            State("Copied");
        }catch(Exception){State("Clipboard busy",true);}
    }
    void CopyThread(bool json=false){
        if(Thread.Messages.Count>0&&running==null)Put(Transcript.Export(active,Thread,json));
    }
    void ChatBar()
    {
        chatBar.Visibility=customPage||Thread.Messages.Count==0?Visibility.Collapsed:Visibility.Visible;
        if(chatBar.Visibility==Visibility.Collapsed)return;
        var totals=new Transcript(Thread.Messages);
        var tally=Text($"{totals.Messages} msg  ·  {Transcript.Plural(totals.Tools,"tool")}",p.Soft,11,true);
        tally.ToolTip=$"{totals.Tokens} tokens · {totals.Input} in · {totals.Output} out";
        var copy=Tap(p,"Copy conversation",()=>CopyThread(),icon:Lucide.Copy);
        copy.ToolTip="Copy the current chat   Ctrl+Shift+C\n"+Transcript.CopyNote;
        var usage=Tap(p,"Usage",Usage,icon:Lucide.ChartNoAxesColumn);
        usage.ToolTip="View conversation totals and copy as JSON";
        var row=Line(tally,usage,copy);
        CompactAction(copy,row,"Copy chat");
        chatBar.Child=row;
        chatBar.Padding=new Thickness(7,1,0,1);
        chatBar.BorderThickness=new Thickness(0,0,0,1);chatBar.BorderBrush=p.Stroke;
    }
    TextBox Readable(string value,string caption,bool mono=false)
    {
        var b=Field(p,caption,true,0);b.Text=value;b.IsReadOnly=true;b.IsUndoEnabled=false;
        b.VerticalScrollBarVisibility=ScrollBarVisibility.Disabled;
        b.HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled;
        b.IsReadOnlyCaretVisible=true;b.Margin=new Thickness(-2,1,-2,1);
        if(mono){b.FontSize=12;b.FontFamily=Paint.Mono;}
        return b;
    }
    StackPanel Metrics(params (string label,string value)[] items){
        var body=new StackPanel();
        foreach(var (label,value) in items){
            var caption=Text(label,p.Soft,11);caption.Width=125;caption.VerticalAlignment=VerticalAlignment.Top;
            var reading=Copy(value,p.Text,12,true);reading.FontFamily=Paint.Mono;
            reading.HorizontalAlignment=HorizontalAlignment.Right;reading.TextAlignment=TextAlignment.Right;
            var line=new DockPanel{Margin=new Thickness(0,3,0,3)};
            line.Children.Add(caption);line.Children.Add(reading);body.Children.Add(line);
        }
        return body;
    }
    UIElement Fold(string label,Func<StackPanel> build,UIElement caption)
    {
        var target=new Border{Visibility=Visibility.Collapsed};
        var arrow=new ChatIcon(Lucide.ChevronDown,p.Accent,14){Margin=new Thickness(4,0,0,0)};
        var toggle=Ui.Button(p,Line(Text(label,p.Accent,11,true),arrow),label,()=>{
            bool open=target.Visibility!=Visibility.Visible;
            if(open)target.Child??=build();
            target.Visibility=open?Visibility.Visible:Visibility.Collapsed;
            arrow.Set(open?Lucide.ChevronUp:Lucide.ChevronDown,p.Accent);
            if(open)Dispatcher.BeginInvoke(()=>{if(target.IsVisible)target.BringIntoView(new Rect(0,0,target.ActualWidth,Math.Min(250,target.ActualHeight)));});
        },true);
        toggle.Height=28;toggle.Padding=new Thickness(6,2,4,2);
        var bar=Line(caption,toggle);bar.Margin=new Thickness(0,4,0,0);
        return Group(bar,target);
    }
    void Usage(){
        if(running!=null)return;
        var totals=new Transcript(Thread.Messages);
        var page=PageView("Conversation usage");
        var headline=Text(totals.Tokens+" tokens",p.Text,20,true);
        var rate=Text(totals.Speed,p.Plot[2],15,true);
        var card=Group(Line(headline,rate),Caption(p,"OUTPUT SPEED  /  "+active.ToString().ToUpperInvariant()),
            Metrics(("Input",totals.Input),("Output",totals.Output),("Request time",totals.Duration),
                ("Timed replies",$"{totals.TimedReplies} of {totals.Requests}"),
                ("Requests",totals.Requests.ToString()),("Interrupted",totals.Failed.ToString()),
                ("Reported totals",totals.Reported.ToString()),("Estimated totals",totals.Estimated.ToString()),
                ("Unknown totals",totals.Unmetered.ToString()),("Tool requests",totals.Tools.ToString())));
        page.Children.Add(Frame(p,card,14));
        page.Children.Add(Caption(p,"BY MODEL"));
        foreach(var group in Thread.Messages.Where(t=>t.Reply!=null).GroupBy(t=>t.Reply!.Model??t.Reply!.Requested)){
            var m=new Transcript(group);
            var name=Copy(ModelLabel(group.Key),p.Text,13,true);name.FontFamily=Paint.Mono;
            var block=Group(name,Copy($"{Transcript.Plural(m.Requests,"request")}  ·  {m.Input} in  ·  {m.Output} out  ·  {m.Speed}",p.Soft,12));
            block.Margin=new Thickness(2,4,2,7);page.Children.Add(block);
        }
        if(totals.Requests==0)page.Children.Add(Copy("No model requests yet.",p.Soft));
        page.Children.Add(Caption(p,"EXPORT THIS CHAT"));
        var actions=Row();
        actions.Children.Add(Tap(p,"Copy conversation",()=>CopyThread(),true,icon:Lucide.Copy));
        actions.Children.Add(Tap(p,"Copy JSON",()=>CopyThread(true),icon:Lucide.FileBraces));
        page.Children.Add(actions);
        foreach(var note in new[]{Transcript.CopyNote,Transcript.SpeedNote,Transcript.EstimateNote,
            "Totals add each request, including repeated context. They do not measure your subscription balance. Chats clear when Maple exits."}){
            var text=Copy(note,p.Soft,12);text.Margin=new Thickness(2,9,2,2);page.Children.Add(text);
        }
        ContentView(Scroll(page),true);
    }
    static string DateLabel(DateTimeOffset at)=>at.ToString("yyyy-MM-dd HH:mm:ss.fff zzz");
    StackPanel ReplyDetails(ReplyInfo r)
    {
        var info=Group(Caption(p,"REQUEST"),Metrics(("Provider",r.ProviderName),("Route",r.Route),("Selected",ModelLabel(r.Requested))));
        void Add(string key,string? value){if(!string.IsNullOrEmpty(value))info.Children.Add(Metrics((key,value)));}
        Add("Reported model ID",r.Model);Add("Service tier",r.Tier);Add("HTTP",r.Http?.ToString());
        Add("Response ID",r.Id);Add("Request ID",r.RequestId);Add("Outcome",r.Outcome);Add("Finish",r.Finish);
        Add("Sent",DateLabel(r.Started));if(r.Ended is {} end)Add("Ended",DateLabel(end));
        if(r.CreatedUnix is long stamp and <=253402300799)Add("Server created",DateLabel(DateTimeOffset.FromUnixTimeSeconds(stamp).ToLocalTime()));
        info.Children.Add(Caption(p,"TOKENS"));
        Add("Input",ReplyInfo.Count(r.InputCount,r.Input==null));Add("Output",ReplyInfo.Count(r.OutputCount,r.Output==null));
        Add("Total",ReplyInfo.Count(r.TotalCount,r.ApproximateTotal));
        if(r.CountSource!=null)Add("Server count",r.CountSource);
        foreach(var (key,count) in r.Counters){
            string name=key.Replace("input_tokens_details.","input ").Replace("prompt_tokens_details.","input ")
                .Replace("completion_tokens_details.","output ").Replace("output_tokens_details.","output ")
                .Replace("billed_units.","billed ").Replace("_"," ");
            var field=Copy(name,p.Soft,12);field.ToolTip=key;
            info.Children.Add(Line(field,Text(count.ToString("N0"),p.Text,12,true)));
        }
        if(r.ContextUsed!=null||r.ContextSize!=null)Add("Context",$"{r.ContextUsed?.ToString("N0")??"—"} / {r.ContextSize?.ToString("N0")??"—"}");
        Add("Session cost",r.ContextCost);
        info.Children.Add(Caption(p,"PERFORMANCE"));
        Add("Output speed",r.Speed);
        Add("Speed source",r.SpeedSource);
        Add("Delivery",r.Delivery+(r.Chunks>1?" · "+ReplyInfo.DurationText(r.TextSpanMs):""));
        Add("Visible text",r.SecondaryTextSpeed);
        void Time(string name,double? ms){if(ms.HasValue)Add(name,ReplyInfo.DurationText(ms.Value));}
        Time("First text",r.FirstMs);Time("Last text",r.LastMs);Time("Total time",r.ElapsedMs);
        Time("Server first",r.ServerFirstMs);Time("Server gen.",r.GenerationMs);Time("Server total",r.ServerElapsedMs);
        Add("Stream",$"{Transcript.Plural(r.Events,"event")} · {Transcript.Plural(r.Chunks,"text chunk")}");Add("Characters",r.Characters.ToString("N0"));
        Add("Chat context",Transcript.Plural(r.Messages,"message"));Add("Tools offered",r.ToolsOffered.ToString());
        info.Children.Add(Copy(Transcript.SpeedNote,p.Soft,12));
        if(r.Input==null||r.Output==null||r.TextRate!=null)info.Children.Add(Copy(Transcript.EstimateNote,p.Soft,12));
        info.Children.Add(Tap(p,"Copy metadata",()=>Put(Transcript.Json(r)),icon:Lucide.Copy));
        return info;
    }
    void ToolCard(ToolTrace trace)
    {
        var time=Text(trace.Proposed.ToString("HH:mm:ss"),p.Soft,11);
        var name=Text(trace.Name,p.Text,12,true);name.ToolTip=trace.Name;
        var kind=WithIcon(new ChatIcon(ToolIcon(trace.Name.Replace('_',' ')),p.Accent,15),Text("TOOL   ",p.Accent,11,true));
        var head=Line(name,time);head.Children.Insert(0,kind);
        string state=(trace.AutoApproved?"YOLO  ·  ":"")+trace.Status+(trace.ElapsedMs is double ms?"  ·  "+ReplyInfo.DurationText(ms):"");
        var status=Text(state,trace.Problem==null?p.Plot[2]:p.Plot[1],11,true);
        var block=Group(head,Fold("Tool details",()=>{
            var fields=Group(Copy(trace.Summary,p.Soft,12),Metrics(("Runner",trace.Source),("Requested by",trace.Origin),
                ("Requested",DateLabel(trace.Proposed))));
            if(trace.Approved is {} at)fields.Children.Add(Metrics(("Approval",trace.AutoApproved?"YOLO mode":"Manual"),("Approved",DateLabel(at))));
            if(trace.PauseReason!=null)fields.Children.Add(Copy(trace.PauseReason,p.Soft,12));
            if(trace.Ended is {} ended)fields.Children.Add(Metrics(("Ended",DateLabel(ended))));
            fields.Children.Add(Caption(p,"ARGUMENTS"));
            fields.Children.Add(Readable(trace.Arguments,"Tool arguments",true));
            var buttons=Row();buttons.Children.Add(Tap(p,"Copy metadata",()=>Put(Transcript.Json(trace)),icon:Lucide.Copy));
            if(trace.Arguments!="No parameters")buttons.Children.Add(Tap(p,"Copy arguments",()=>Put(trace.Arguments),icon:Lucide.FileBraces));
            fields.Children.Add(buttons);
            if(trace.Characters>0){
                fields.Children.Add(Caption(p,$"RESULT   {trace.Characters:N0} chars  ·  {trace.PreviewState}"));
                if(trace.Result is string value){
                    if(trace.Characters>value.Length)fields.Children.Add(Copy("Showing the first 9,000 characters.",p.Soft,12));
                    fields.Children.Add(Readable(value,"Local result",true));
                    fields.Children.Add(Tap(p,"Copy result",()=>Put(value),icon:Lucide.Copy));
                }
            }
            return fields;
        },status));
        if(trace.Problem!=null)block.Children.Add(Copy(trace.Problem,p.Plot[1],12));
        var tile=Frame(p,block,12);tile.Margin=new Thickness(1,9,7,0);
        transcript.Children.Add(tile);
    }
}
