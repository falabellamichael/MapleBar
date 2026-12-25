using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Text.Json.Nodes;

namespace MapleBar;

internal static class DeskTests
{
    internal static void Storage(string path,Action<bool,string> test)
    {
        var folder=Directory.CreateTempSubdirectory("MapleNotes-");
        var file=Path.Combine(folder.FullName,"notebook.dpapi");
        try{
            var book=new Notebook(folder.FullName);
            var note=book.Save("Proof","Maple is local.");
            var reopened=new Notebook(folder.FullName);
            test(reopened.Read().Single()==note&&!Encoding.UTF8.GetString(File.ReadAllBytes(file)).Contains(note.Body),
                "encrypted notebook write and reopen");
            reopened.Save("Proof","Revised",note.LocalId);
            test(book.Read().Single().Body=="Revised","note edit by identity");
        }finally{File.Delete(file);folder.Delete();}
        var day=DateTime.Today.AddDays(2);
        var e=new Entry("Example","Draft",day,day.AddDays(1),true);
        bool submitted=false;
        Organizer.AddEvent(e,false,default,(name,body,_)=>{
            submitted=name=="vivaldi_create_event"&&body["calendar"]?.ToString()=="primary"&&
                body["start"]?.ToString()==day.ToString("yyyy-MM-dd")&&
                body["end"]?.ToString()==day.AddDays(1).ToString("yyyy-MM-dd")&&body["allow_conflict"]?.GetValue<bool>()==false;
            return Task.FromResult("""{"success":true,"created":true,"event":{"event_id":"fixture"}}""");
        }).GetAwaiter().GetResult();
        test(submitted,"Google primary, exclusive all-day and overlap guard");
        bool invalid=false;
        try{Organizer.CalendarBody(e with{End=day},false);}catch(PanelError){invalid=true;}
        test(invalid,"reject invalid duration");
        var timed=e with{AllDay=false,Start=day.AddHours(14),End=day.AddHours(15)};
        var body=Organizer.CalendarBody(timed,false);
        test(DateTimeOffset.Parse(body["start"]!.ToString()).LocalDateTime==timed.Start,"timed event preserves local date and offset");
        bool rejected=false;
        try{Organizer.AddEvent(timed,false,default,(_,_,_)=>Task.FromResult("{}")).GetAwaiter().GetResult();}
        catch(PanelError){rejected=true;}
        test(rejected,"unconfirmed event cannot be reported successful");
        var result=new StringBuilder();
        string[] streams=[
            "data: {\"type\":\"content-delta\",\"delta\":{\"message\":{\"content\":{\"text\":\"maple\"}}}}\n\ndata: {\"type\":\"message-end\"}\n",
            "data: {\"choices\":[{\"delta\":{\"content\":\"maple\"}}]}\ndata: [DONE]\n",
            "{\"type\":\"delta\",\"delta\":\"maple\"}\n{\"type\":\"done\"}\n"
        ];
        bool beforeEnd=true;
        foreach(var stream in streams){
            using var reader=new StringReader(stream);
            MapleLink.StreamReply(reader,x=>{beforeEnd&=reader.Peek()!=-1;result.Append(x);},default).GetAwaiter().GetResult();
        }
        test(beforeEnd&&result.ToString()=="maplemaplemaple","Cohere, REACH and private pipe emit before the terminal event");
        ChatChecks.Run(test);
        const string action="~~~maple_tool\n{\"name\":\"pc_status\",\"arguments\":{}}\n~~~";
        test(Proposal.Parse(action,DesktopTools.Builtins).Action?.Name=="pc_status"&&
            Proposal.Parse(action.Replace("pc_status","not_a_tool"),DesktopTools.Builtins).Action==null&&
            Proposal.Parse(action[..^3],DesktopTools.Builtins).Action==null,"accept only complete advertised actions");
    }
}
internal sealed partial class Strip
{
    string PreviewSuffix=>paint.Scenic?"-"+paint.Theme:(paint.Tokyo?"-tokyo":paint.Sakura?"-sakura":"")+(paint.Night?"-dark":"");
    internal void CheckDesk(string path,Action<bool,string> test,Snapshot events){
        var suffix=PreviewSuffix;
        var sample=new Entry("Workshop","Review the mountain sketches.",DateTime.Today.AddHours(13),
            DateTime.Today.AddHours(14),Place:"Studio");
        foreach(var page in new[]{Page.Notes,Page.Events}){
            var form=new QuickEntry(paint,page,null,sample);
            var root=(FrameworkElement)form.Content;form.Content=null;
            root.Measure(new Size(388,1000));root.Arrange(new Rect(0,0,388,root.DesiredSize.Height));root.UpdateLayout();
            Verify.Export(root,Path.Combine(path,$"New-{page}{suffix}.png"));
            test(root.ActualHeight<700&&root.ActualWidth==388&&
                (page!=Page.Events||form.EventDraft()==sample),"editor "+page);
            form.Close();
        }
        var session=new Chats();
        var desk=new MapleDesk(this,paint,new Options{Theme=paint.Theme},session,true);
        desk.Proof(path,suffix,test);
        desk.Close();
        var panel=new MapleDesk(this,paint,new Options{Theme=paint.Theme},new Chats(),true);
        panel.ProofSide(path,suffix,test,events);
        panel.Close();
    }
}
internal sealed partial class MapleDesk
{
    internal void Proof(string path,string suffix,Action<bool,string> test)
    {
        var view=(FrameworkElement)Content;Content=null;
        input.Text="/spotify";
        test(Commands.Roots.Count==100&&Commands.Roots.All(x=>Commands.Resolve("/"+x.Path,out _)==x),
            "100 unique slash commands resolve");
        test(this.matches.Length==18&&this.matches.All(e=>e.Tool?.Spec.Name.StartsWith("spotify_")==true)&&
            optionsList.Children.Count>0,"Spotify menu has 18 subcommands");
        test(DesktopTools.Builtins.All(t=>Commands.Actions.Any(a=>a.Tool?.Spec.Name==t.Name))&&
            Commands.Resolve("/spotify volume 42",out var levelArg)?.Tool is {} volume&&
            volume.Bind(volume.InputArgs(levelArg)).Field("level")=="42","Slash catalog covers every built-in tool and binds typed arguments");
        input.Clear();
        test(slashMenu==null&&Thread.Messages.Count==0,"Slash menu closes without executing a tool");
        var symbols=Enum.GetValues<Lucide>();
        var sheet=new System.Windows.Controls.Primitives.UniformGrid{Columns=13,Background=p.Panel};
        foreach(var glyph in symbols)sheet.Children.Add(new ChatIcon(glyph,p.Accent,24));
        var size=new Size(13*36,Math.Ceiling(symbols.Length/13d)*36);
        sheet.Measure(size);sheet.Arrange(new Rect(size));sheet.UpdateLayout();
        Verify.Export(sheet,Path.Combine(path,"Chat-icons"+suffix+".png"));
        var missing=sheet.Children.OfType<ChatIcon>().Where(icon=>
            System.Windows.Media.VisualTreeHelper.GetDrawing(icon)?.Bounds is not {Width:>2,Height:>2});
        test(!missing.Any(),$"render {symbols.Length} Lucide icons {string.Join(", ",missing.Select(i=>i.Kind))}");
        bool HasIcon(string name,Lucide glyph)=>Strip.Descendants(view).OfType<Button>()
            .Any(b=>AutomationProperties.GetName(b)==name&&Strip.Descendants(b).OfType<ChatIcon>().Any(i=>i.Kind==glyph));
        void Export(string name,int h=855){
            Height=h;
            // Detached previews have no presentation source. Check the entire
            // branch so collapsed pages don't contribute stale button bounds.
            bool Shown(DependencyObject? node){
                for(;node!=null;node=System.Windows.Media.VisualTreeHelper.GetParent(node))
                    if(node is UIElement element&&element.Visibility!=Visibility.Visible)return false;
                return true;
            }
            void LayoutAt(int width){
                view.Measure(new Size(width,h));view.Arrange(new Rect(0,0,width,h));view.UpdateLayout();
            }
            LayoutAt(MinPanelWidth);
            var outside=Strip.Descendants(view).OfType<Button>()
                .Where(b=>Shown(b)&&b.ActualWidth>0&&b.ActualHeight>0)
                .Where(b=>{
                    double x=b.TranslatePoint(new Point(),view).X;
                    return x<0||x+b.ActualWidth>MinPanelWidth-GripWidth;
                }).Select(AutomationProperties.GetName).ToList();
            test(outside.Count==0,name+" narrow panel buttons clear resize edge "+string.Join(", ",outside));
            test(panelTitle.TranslatePoint(new Point(panelTitle.ActualWidth,0),brand).X<=
                System.Windows.Controls.Primitives.LayoutInformation.GetLayoutSlot(brand).Width+1,
                name+" narrow title fits");
            if(p.Tokyo&&name is "YOLO-chat" or "Tuning" or "Review" or "Connections")
                Verify.Export(view,Path.Combine(path,name+"-narrow"+suffix+".png"));
            LayoutAt(DefaultPanelWidth);
            Verify.Export(view,Path.Combine(path,name+suffix+".png"));
            bool layout=customPage?composer.Visibility==Visibility.Collapsed&&content.ActualHeight>h-170
                :composer.Visibility==Visibility.Visible&&composer.ActualWidth>350;
            test(view.ActualHeight==h&&view.ActualWidth==DefaultPanelWidth&&content.ActualWidth>370&&layout,name+" layout");
            var cropped=Strip.Descendants(view).OfType<Button>().Where(b=>b.ActualWidth>0&&b.Visibility==Visibility.Visible)
                .Where(b=>Strip.Descendants(b).OfType<ChatIcon>().Any()).Where(b=>{
                    double x=b.TranslatePoint(new Point(),view).X;
                    return string.IsNullOrWhiteSpace(AutomationProperties.GetName(b))||x<0||x+b.ActualWidth>view.ActualWidth;
                }).Select(AutomationProperties.GetName).ToList();
            test(cropped.Count==0,name+" named icon controls fit the panel "+string.Join(", ",cropped));
        }
        void CheckScroll(FrameworkElement parent,string label){
            if(SystemParameters.HighContrast)return;
            var track=Strip.Descendants(parent).OfType<MapleScrollTrack>().FirstOrDefault(t=>t.ActualHeight>0&&t.Maximum>0);
            var grip=track?.Thumb.Template.FindName("Grip",track.Thumb) as Border;
            test(track is {Orientation:Orientation.Vertical,IsDirectionReversed:true}&&track.Thumb.ActualWidth==12
                &&grip?.ActualWidth==4&&grip.Background==p.Accent,
                $"{label} {track?.Orientation} hit {track?.Thumb.ActualWidth} grip {grip?.ActualWidth} ink {grip?.Background}");
        }
        Export("Desk");
        var logo=(System.Windows.Media.Imaging.BitmapSource)headerLogo.Source;
        test(brand.Children[0]==headerLogo&&headerLogo is { ActualWidth:30,ActualHeight:30 }
            &&logo.IsFrozen&&logo.PixelWidth==120&&logo.PixelHeight==120,
            p.Name+" embedded SimpleRAG logo fits the chat header");
        // Sample the transparent padding and the midtone of the large glass pane.
        var pixel=new byte[4];
        logo.CopyPixels(new Int32Rect(0,0,1,1),pixel,4,0);
        test(pixel[3]==0,p.Name+" transparent logo corners");
        logo.CopyPixels(new Int32Rect(53,64,1,1),pixel,4,0);
        var accent=((System.Windows.Media.SolidColorBrush)p.PrimaryFill).Color;
        bool matches=accent==System.Windows.Media.Colors.White
            ?pixel[0]==pixel[1]&&pixel[1]==pixel[2]&&pixel[2]>165
            :Math.Abs(pixel[0]-accent.B)<20&&Math.Abs(pixel[1]-accent.G)<20&&Math.Abs(pixel[2]-accent.R)<20;
        test(matches&&pixel[3]==255,p.Name+" logo follows the primary accent");
        test(HasIcon("Send",Lucide.ArrowUp)&&HasIcon("New chat",Lucide.SquarePen)&&
            HasIcon("Maple AI settings",Lucide.Settings)&&HasIcon("Refresh models",Lucide.RefreshCw)&&
            HasIcon("Attach a text file",Lucide.Paperclip)&&HasIcon("Review clipboard text",Lucide.ClipboardPaste)&&
            Enum.GetValues<Provider>().All(key=>HasIcon(key.ToString(),ProviderIcon(key))),"chat toolbar and provider icons");
        const string pin="Keep open and reserve space beside apps";
        Click(pin);Export("Chat-pinned");
        test(HasIcon(pin,Lucide.PinOff)&&prefs.Pinned,"pin changes to unpin");
        Click(pin);view.UpdateLayout();
        test(HasIcon(pin,Lucide.Pin)&&!prefs.Pinned,"unpin restores pin");
        catalogs[active]=new([Model,"sample-model"]);
        Models();Export("Chat-models");
        test(HasIcon(Model,Lucide.Check)&&HasIcon("sample-model",Lucide.ChevronRight),"model selector marks only the current model");
        Click("Back");
        var initialModel=Model;
        const string alias=NemotronSession.ModelId,other="qwen4-35b-petpig",nemotron="Nemotron-Cascade-3-30b-a3b (AMD)";
        prefs.Models[active]=alias;
        ApplyCatalog(new([alias,other]));
        var example=new ReplyInfo(active,alias,[],0);
        example.End("Complete");
        Thread.Messages.Add(new("assistant","Ready."){Reply=example});
        Home();Models();
        ApplyCatalog(new([alias,other],Names:new Dictionary<string,string>{{alias,nemotron},{other,"Qwen4 (NVIDIA)"}}));
        Export("Chat-models-refresh");
        test(Model==alias&&modelText.Text==nemotron&&replyLabels.Single().Label.Text==nemotron&&
            HasIcon(nemotron,Lucide.Check)&&HasIcon("Qwen4 (NVIDIA)",Lucide.ChevronRight),
            "refresh updates picker and replies for unchanged Nemotron ID");
        Click("Qwen4 (NVIDIA)");
        test(Model==other&&modelText.Text=="Qwen4 (NVIDIA)"&&replyLabels.Single().Label.Text==nemotron,
            "selecting the real Qwen keeps Nemotron history and sends the separate ID");
        prefs.Models[active]="qwen4-35b";
        ApplyCatalog(new([other,NemotronSession.ModelId],Names:new Dictionary<string,string>{{NemotronSession.ModelId,nemotron}}));
        test(Model==NemotronSession.ModelId&&modelText.Text==nemotron,"REACH migrates the saved Nemotron alias even when Qwen is first");
        Thread.Messages.Clear();catalogs.Clear();prefs.Models[active]=initialModel;
        SelectProvider(active,false);
        var idleSize=composer.RenderSize;
        SetBusy(true);State("Thinking");thinking.Phase=.245;
        Export("Thinking");
        test(HasIcon("Stop",Lucide.Square)&&stateIcon.Kind==Lucide.LoaderCircle,"stop and thinking state show dedicated icons");
        test(thinking.Visibility==Visibility.Visible&&!thinking.IsHitTestVisible&&thinking.RenderSize==idleSize
            &&composer.RenderSize==idleSize&&placeholder.Text=="Thinking…","busy overlay fits without shifting the composer");
        SetBusy(false);State("Ready");
        test(thinking.Visibility==Visibility.Collapsed&&placeholder.Text==InputHint,"idle composer restored");
        input.Text="Draft for REACH";
        SelectProvider(Provider.Devin,false);
        test(input.Text==""&&Thread.Messages.Count==0,"provider isolation");
        SelectProvider(Provider.REACH,false);
        test(input.Text=="Draft for REACH","draft restored");
        input.Text=string.Join("\n",Enumerable.Range(1,24).Select(i=>"Draft line "+i));
        Export("Long-draft",740);CheckScroll(input,"Multiline input");
        input.Clear();
        Thread.Messages.Add(new("user","Can you check this PC before I render?"));
        var reply=ChatChecks.Example(Thread.Request(tools));
        Thread.Messages.Add(new("assistant","I can check processor load, available memory and GPU usage first."){Reply=reply,At=reply.Started});
        Propose(Thread,new("pc_status",new JsonObject()),"REACH");
        Home();Export("Review");
        void Click(string name){
            var b=Strip.Descendants(view).OfType<Button>().First(b=>AutomationProperties.GetName(b)==name);
            b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            view.UpdateLayout();
        }
        Click("Decline");
        test(Thread.Pending==null&&Thread.Messages.Last().Tool?.Status=="Declined","review records decline without executing");
        Export("Chat",710);
        test(Strip.Descendants(view).OfType<TextBlock>().Any(t=>t.Text==reply.Speed)&&reply.TokensPerSecond==50,
            "chat shows server generation speed independently of the full request duration");
        Click("Details");Export("Chat-scroll",600);CheckScroll(scroller,"Chat");
        test(HasIcon("Details",Lucide.ChevronUp),"expanded details show collapse icon");
        Export("Details",1416);
        var delivery=Strip.Descendants(view).OfType<TextBlock>().First(t=>t.Text.Contains(" · first "));
        var available=delivery.ActualWidth;
        delivery.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
        test(delivery.Text.EndsWith("One batch")&&delivery.DesiredSize.Width<=available+1,"chat timing and delivery label fit");
        view.UpdateLayout();
        Click("Copy metadata");
        test(previewCopy!=null&&JsonNode.Parse(previewCopy) is JsonObject data&&data["input"]?.ToString()=="1248"&&
            data["tokensPerSecond"]?.GetValue<double>()==50&&data["speedSource"]?.ToString()=="Server","response metadata and speed source");
        Click("Details");
        test(HasIcon("Details",Lucide.ChevronDown),"collapsed details show expand icon");
        var trace=Record(Thread,new("pc_status",new()),"You");
        trace.Begin();trace.End("Completed","CPU 13%   ·   RAM 60%   ·   GPU 5%\nLocal preview only");
        Home();Export("Activity",960);
        var lastCard=(Border)transcript.Children[^1];
        var detail=Strip.Descendants(lastCard).OfType<Button>().First(b=>AutomationProperties.GetName(b)=="Tool details");
        detail.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Export("Tool",1180);
        Click("Copy result");test(previewCopy==trace.Result,"copy individual tool result");
        Click("Copy conversation");
        test(previewCopy!.Contains("render?")&&previewCopy.Contains("pc_status")&&!previewCopy.Contains("Local preview only"),"chat copy excludes unshared output");
        Click("Usage");Export("Usage",950);Click("Copy JSON");
        test(Strip.Descendants(view).OfType<TextBlock>().Any(t=>t.Text==reply.Speed)&&
            JsonNode.Parse(previewCopy!)?["totals"]?["speed"]?.ToString()==reply.Speed,"usage card and JSON agree with the reply speed");
        test(JsonNode.Parse(previewCopy!)?["turns"]?.AsArray().Count==4&&!previewCopy!.Contains("Local preview only"),"copy current thread as JSON");
        Click("Back");Preview("PC status",trace.Result!,trace);Export("Preview",800);Click("Discard");
        test(trace.Result==null&&trace.PreviewState=="Discarded"&&Thread.Attachment=="","discard clears local result");
        Tools();Export("PC-tools",1050);Click("Back");
        const string sample="GPU AMD Radeon RX 6750 XT\nLive core clock 120 MHz\nTemperature 33 C\nGPU power 12 W\nFan 0 RPM\nLive VRAM clock 118 MHz\nHotspot 38 C\nMinimum setting 500 MHz, driver range 500 to 2950 MHz, step 1\nMaximum setting 2614 MHz, driver range 500 to 2950 MHz, step 1\nVoltage setting 1200 mV, driver range 881 to 1200 mV, step 1\nPower limit 0 %, driver range -6 to 15 %, step 1\nMaximum VRAM 2248 MHz, driver range 2248 to 2312 MHz, step 2\nVRAM timing default, options default fast\nZero RPM on\nFan curve 30:35,50:44,65:53,80:62,89:83 (C:%). Range 25 to 100 C, 35 to 100%\nFactory tuning yes\nPreset quiet\nPreset balanced\nAuto tuning undervolt\nAuto tuning gpu\nAuto tuning vram";
        Hardware(0,sample);Export("Tuning",1416);
        Export("Tuning-scroll",680);CheckScroll(content,"Hardware settings");
        test(Strip.Descendants(view).OfType<Button>().Any(b=>AutomationProperties.GetName(b)=="Run benchmark"&&b.ActualWidth>90),"Radeon benchmark action visible");
        Hardware(1,sample);Export("VRAM",1110);
        Hardware(2,"Ryzen 9 5900X\n64 GB across 2 modules\nDIMM A 32 GB DDR4 3600 MT/s\nDIMM B 32 GB DDR4 3600 MT/s");Export("System-RAM",1120);Click("Back");
        Click("Maple AI settings");Export("Connections",1160);
        var beforeRefit=(prefs.Pinned,prefs.SidePanelWidth,Thread,Thread.Draft,content.Children[0]);
        Click("Refit Maple");
        test(beforeRefit==(prefs.Pinned,prefs.SidePanelWidth,Thread,Thread.Draft,content.Children[0]),
            "refit preserves panel settings, draft and open settings page");
        test(!prefs.YoloMode&&yoloBadge.Visibility==Visibility.Collapsed,"YOLO opt-in default");
        Click("Enable YOLO mode");Export("YOLO",1200);
        var restored=System.Text.Json.JsonSerializer.Deserialize<Options>(System.Text.Json.JsonSerializer.Serialize(prefs));
        test(restored?.YoloMode==true&&prefs.YoloMode&&yoloBadge.Visibility==Visibility.Visible&&yoloBadge.ActualWidth>=40,
            "settings enable YOLO, show header control and round trip preference");
        Click("Back");
        var autoTrace=Record(Thread,new("pc_apps",new()),"REACH");
        autoTrace.Begin(true);autoTrace.End("Completed","Maple Bar\nVivaldi");autoTrace.PreviewState="Sent to REACH";
        Home();Export("YOLO-chat",920);
        Click("Turn off YOLO and stop automatic actions");
        test(!prefs.YoloMode&&yoloBadge.Visibility==Visibility.Collapsed,"YOLO header kill switch returns to manual");
        Connections();view.UpdateLayout();Click("Enable YOLO mode");Click("Disable YOLO mode");Click("Back");
        test(!prefs.YoloMode&&Thread.Messages.Count==5,"toggle both directions preserves conversation");
        Preview("File preview","Example file for review.");Export("Context");
        SelectProvider(Provider.Cohere,false);Export("Cohere");
    }
    internal void ProofSide(string path,string suffix,Action<bool,string> test,Snapshot events)
    {
        var view=(FrameworkElement)Content;Content=null;
        input.Text="Draft for REACH";
        var rail=new SideBar(p,true,kind=>SetPage(kind,events));
        rail.Content=null;
        var pair=new DockPanel{UseLayoutRounding=true};
        rail.Face.Width=SideBar.ThicknessDip;
        pair.Children.Add(rail.Face);pair.Children.Add(view);
        void Switch(string name,Emblem kind,int h,string? file=null){
            Height=h;
            var button=Strip.Descendants(rail.Face).OfType<Button>().Single(b=>AutomationProperties.GetName(b)==name);
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            rail.Select(kind);
            int width=SideBar.ThicknessDip+(int)Width;
            pair.Measure(new Size(width,h));pair.Arrange(new Rect(0,0,width,h));pair.UpdateLayout();
            test(PageKind==kind&&rail.Face.ActualWidth==bar.Height&&rail.Face.ActualHeight==h&&view.ActualHeight==h&&
                view.ActualWidth==Width&&view.TranslatePoint(new Point(),pair).X==bar.Height&&
                button.ActualWidth==rail.Face.ActualWidth&&button.ActualHeight>=24,
                name+" fits full left edge at "+h);
            if(file!=null)Verify.Export(pair,Path.Combine(path,file+suffix+".png"));
        }
        void Reflow(int width,int height){
            var size=new Size(SideBar.ThicknessDip+width,height);
            pair.Measure(size);pair.Arrange(new Rect(size));pair.UpdateLayout();
            test(view.ActualWidth==width&&view.ActualHeight==height&&resizeGrip.ActualWidth==GripWidth&&
                resizeGrip.ActualHeight==height&&resizeGrip.TranslatePoint(new Point(),view).X==width-GripWidth&&
                new[]{1d,height/2d,height-1d}.All(y=>
                    System.Windows.Media.VisualTreeHelper.HitTest(view,new Point(width-3,y))?.VisualHit is { } hit&&
                    (hit==resizeGrip||resizeGrip.IsAncestorOf(hit))),
                $"right edge reaches top and bottom at {width}x{height}");
        }
        void CheckArt(){
            var art=Strip.Descendants(view).OfType<ValleyArt>().First(a=>a.ActualHeight>0);
            var area=art.TransformToAncestor(view).TransformBounds(new Rect(art.RenderSize));
            test(Math.Abs(area.Width/area.Height-390d/126)<.01&&area.Right<=Width-GripWidth,"banner remains proportional while resizing");
        }
        FitWidth(2536);
        test(Width==426&&PanelWidthFor(int.MinValue,2536)==360&&PanelWidthFor(int.MaxValue,2536)==1690&&
            PanelWidthFor(1100,790)==526&&PanelWidthFor(426,330)==330&&
            System.Text.Json.JsonSerializer.Deserialize<Options>("{}")?.SidePanelWidth==426,"panel bounds and legacy width");
        Switch("Calendar",Emblem.Calendar,1416,"Side-Calendar");
        test(brand.Children[0] is LauncherArt.Badge { Width:28 },p.Name+" calendar keeps its date badge");
        var month=Strip.Descendants(surface).OfType<MonthGrid>().Single();
        test(month.ActualHeight==273&&Strip.Descendants(surface).OfType<Button>().Any(b=>
            AutomationProperties.GetName(b)=="Train to Montréal"),"full calendar includes fourth event");
        var first=new DateTime(DateTime.Today.Year,DateTime.Today.Month,1);
        month.Choose(((int)first.DayOfWeek+6)%7+DateTime.Today.Day-1);
        pair.UpdateLayout();
        var entries=Strip.Descendants(surface).OfType<Button>().Select(AutomationProperties.GetName).ToList();
        test(entries.Contains("Studio day")&&!entries.Contains("Train to Montréal"),"side calendar filters the selected day");
        BeginResize(423);
        ResizeTo(714);ResizeTo(714);Reflow(717,1416);
        test(prefs.SidePanelWidth==426&&Strip.Descendants(surface).OfType<MonthGrid>().Single()==month&&
            !Strip.Descendants(surface).OfType<Button>().Any(b=>AutomationProperties.GetName(b)=="Train to Montréal"),
            "calendar resize has no cumulative drift and retains selection");
        EndResize(true);Reflow(426,1416);
        BeginResize(420);ResizeTo(738);EndResize(false);
        Reflow(744,1416);
        test(prefs.SidePanelWidth==744&&System.Text.Json.JsonSerializer.Deserialize<Options>(
            System.Text.Json.JsonSerializer.Serialize(prefs))?.SidePanelWidth==744,"commit width and reload setting");
        Verify.Export(pair,Path.Combine(path,"Calendar-wide"+suffix+".png"));
        CheckArt();
        FitWidth(648);Reflow(432,1416);
        FitWidth(2536);Reflow(744,1416);
        test(prefs.SidePanelWidth==744,"temporary display clamp preserves saved size");
        Switch("Maple AI",Emblem.Assistant,640);
        test(brand.Children[0]==headerLogo,p.Name+" restores logo after calendar");
        test(input.Text=="Draft for REACH"&&!started,"calendar switch preserves the unsent draft without connecting");
        BeginResize(740);ResizeTo(-900);EndResize(false);Reflow(360,640);
        test(input.Text=="Draft for REACH"&&composer.ActualWidth==328&&
            Strip.Descendants(composer).OfType<Button>().Count(b=>b.ActualWidth>24&&
                b.TranslatePoint(new Point(b.ActualWidth,0),view).X<=MinPanelWidth-GripWidth)>=5,"narrow composer actions fit and preserve draft");
        Verify.Export(pair,Path.Combine(path,"AI-narrow"+suffix+".png"));
        input.Clear();
        Switch("Calendar",Emblem.Calendar,640);
        BeginResize(354);ResizeTo(9000);ResizeTo(878);EndResize(false);
        Switch("Maple AI",Emblem.Assistant,1040,"AI-wide");
        CheckArt();
        test(Width==884&&prefs.SidePanelWidth==884,"pointer returns smoothly from maximum width");
        CommitWidth(DefaultPanelWidth);
        test(Width==426&&prefs.SidePanelWidth==426,"reset panel to default");
        Switch("Maple AI",Emblem.Assistant,1416,"Side-AI");
        pair.Children.Clear();rail.Close();
        // The right rail opens the panel in the opposite direction, with its grip on the left.
        // Test under the left-rail geometry because Resizable() captures the rail side at construction.
        var rightRail=new SideBar(p,true,kind=>SetPage(kind,events),true);
        rightRail.Content=null;rightRail.Face.Width=SideBar.ThicknessDip;
        var flipped=new Grid{UseLayoutRounding=true};
        flipped.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
        flipped.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(SideBar.ThicknessDip)});
        flipped.Children.Add(view);flipped.Children.Add(rightRail.Face);
        System.Windows.Controls.Grid.SetColumn(rightRail.Face,1);
        void FlipSwitch(string name,Emblem kind,int h,string? file=null){
            Height=h;
            var button=Strip.Descendants(rightRail.Face).OfType<Button>().Single(b=>AutomationProperties.GetName(b)==name);
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            rightRail.Select(kind);
            int width=SideBar.ThicknessDip+(int)Width;
            flipped.Measure(new Size(width,h));flipped.Arrange(new Rect(0,0,width,h));flipped.UpdateLayout();
            test(PageKind==kind&&rightRail.Face.ActualWidth==bar.Height&&rightRail.Face.ActualHeight==h&&
                view.ActualHeight==h&&view.ActualWidth==Width&&
                rightRail.Face.TranslatePoint(new Point(),flipped).X==Width&&
                view.TranslatePoint(new Point(),flipped).X==0&&button.ActualHeight>=24,
                name+" fits full right edge at "+h);
            if(file!=null)Verify.Export(flipped,Path.Combine(path,file+suffix+"-right.png"));
        }
        CommitWidth(DefaultPanelWidth);
        SyncResizeEdge(true);
        FlipSwitch("Maple AI",Emblem.Assistant,1040,"Side-AI");
        test(resizeGrip.ActualWidth==GripWidth&&resizeGrip.TranslatePoint(new Point(),view).X==0,
            "right rail moves resize grip to the left inner edge");
        FlipSwitch("Calendar",Emblem.Calendar,1040,"Side-Calendar");
        SyncResizeEdge(false);
        // Verify the mirrored bottom theme artwork renders inside the right rail (not clipped off-screen).
        int railX=(int)Width;
        var rightBmp=new System.Windows.Media.Imaging.RenderTargetBitmap(railX+SideBar.ThicknessDip,1040,96,96,System.Windows.Media.PixelFormats.Pbgra32);
        rightBmp.Render(flipped);
        var bgPx=new byte[4];var artPx=new byte[SideBar.ThicknessDip*125*4];
        rightBmp.CopyPixels(new Int32Rect(railX+SideBar.ThicknessDip/2,500,1,1),bgPx,4,0);
        rightBmp.CopyPixels(new Int32Rect(railX,1040-125,SideBar.ThicknessDip,125),artPx,SideBar.ThicknessDip*4,0);
        int artDiff=0;
        for(int i=0;i<artPx.Length;i+=4)
            if(Math.Abs(artPx[i]-bgPx[0])+Math.Abs(artPx[i+1]-bgPx[1])+Math.Abs(artPx[i+2]-bgPx[2])>24)artDiff++;
        test(artDiff>100,p.Name+" right rail renders bottom theme artwork ("+artDiff+" px)");
        test(!rightRail.Right||rightRail.Face.ActualWidth==SideBar.ThicknessDip,
            "right rail keeps the 24-DIP launcher width");
        flipped.Children.Clear();rightRail.Close();
    }
}
