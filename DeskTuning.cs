using System.IO;
using System.Windows;
using System.Windows.Controls;
using static MapleBar.MapleControls;
using static MapleBar.Ui;

namespace MapleBar;

internal sealed partial class MapleDesk
{
    void Hardware(int section=0,string? sample=null)
    {
        if(running!=null||Thread.Pending!=null){State("Review action",true);return;}
        var page=PageView("Hardware tuning");
        var tabs=Row();
        foreach(var (index,title,glyph) in new[]{(0,"Radeon",Lucide.Gpu),(1,"VRAM + fan",Lucide.Fan),(2,"System RAM",Lucide.MemoryStick)})
            tabs.Children.Add(Tap(p,title,()=>Hardware(index),section==index,icon:glyph));
        tabs.Children.Add(IconButton(p,Lucide.RefreshCw,"Refresh hardware",()=>Hardware(section)));
        page.Children.Add(tabs);
        var body=new StackPanel{Margin=new Thickness(0,8,0,0)};
        var scrolled=Scroll(body);
        var dock=new DockPanel();
        DockPanel.SetDock(page,Dock.Top);
        dock.Children.Add(page);dock.Children.Add(scrolled);
        ContentView(dock,true);
        if(sample!=null){Render(sample);return;}
        if(preview)return;
        var cancel=CancellationTokenSource.CreateLinkedTokenSource(life.Token);
        cancel.CancelAfter(TimeSpan.FromSeconds(20));
        void Unload(object sender,RoutedEventArgs e)=>cancel.Cancel();
        scrolled.Unloaded+=Unload;
        body.Children.Add(Copy(section==2?"Reading memory modules…":"Reading the AMD driver…",p.Soft));
        Load();

        async void Load(){
            try{
                var result=section==2?await PcControl.Ram(new("pc_ram",new()),cancel.Token)
                    :await PcControl.Gpu(new("pc_gpu",new()),cancel.Token);
                if(!cancel.IsCancellationRequested)Render(result);
            }catch(Exception ex){
                if(!life.IsCancellationRequested&&content.Children.Contains(dock)){
                    body.Children.Clear();body.Children.Add(Copy(MapleLink.Problem(ex),p.Plot[1]));
                }
            }finally{scrolled.Unloaded-=Unload;cancel.Dispose();}
        }

        void Render(string result){
            body.Children.Clear();
            if(section==2){MemoryPage(body,result);return;}
            var lines=result.Replace("\r","").Split('\n');
            string Read(string prefix)=>lines.FirstOrDefault(line=>line.StartsWith(prefix+" ",StringComparison.Ordinal))?[(prefix.Length+1)..]??"";
            var title=Text(Read("GPU"),p.Text,14,true);
            string metrics=section==0?$"Core {Read("Live core clock")}   ·   {Read("Temperature")}   ·   {Read("GPU power")}":
                $"VRAM {Read("Live VRAM clock")}   ·   {Read("Fan")}   ·   {Read("Hotspot")} hotspot";
            var summary=Group(title,Copy(metrics,p.Accent,12,true),
                Copy("Check validates against the driver. It cannot predict stability. Apply changes one setting and can interrupt the display.",p.Soft,12));
            body.Children.Add(Frame(p,summary,12));
            var latest=sample==null?GpuBenchmark.Latest():null;
            var run=Tap(p,"Run benchmark",async ()=>await RunDirect(new("pc_gpu",new(){["action"]="benchmark"})),true,icon:Lucide.Gauge);
            var info=Group(Text("Quick benchmark",p.Text,13,true),Copy("Vulkan  ·  FP32 + VRAM",p.Soft,12));
            var bench=Group(Line(info,run));
            if(latest!=null){
                var score=Copy(latest.Score,p.Accent,13,true);
                score.Margin=new Thickness(0,7,0,0);
                bench.Children.Add(score);
                var stamp=latest.When.ToLocalTime().ToString("MMM d, h:mm:ss tt")+"  ·  "+latest.Duration;
                bench.Children.Add(Fold("Metrics",()=>BenchmarkDetails(latest),Copy(stamp,p.Soft,12)));
                bench.Children.Add(Fold("Compare runs",()=>Group(Copy(GpuBenchmark.Compare(GpuBenchmark.Recent()),p.Text,12)),
                    Copy("History by voltage",p.Soft,12)));
            }
            var cardBench=Frame(p,bench,11,false);cardBench.Margin=new Thickness(0,7,0,0);
            body.Children.Add(cardBench);
            foreach(var setting in Tuning.Settings.Where(x=>x.Memory==(section==1))){
                string detail=Read(setting.Prefix);
                if(detail.Length==0)continue;
                string current=detail.Split(' ')[0].TrimEnd(',');
                bool choice=setting.Choices!="";
                string[] options=setting.Key switch{
                    "preset" or "auto"=>lines.Where(x=>x.StartsWith(setting.Prefix+" ")).Select(x=>x[(setting.Prefix.Length+1)..].Split(' ')[0]).ToArray(),
                    "timing" when detail.Contains("options ")=>detail.Split("options ")[1].Split(' '),
                    _=>setting.Choices.Split(' ')
                };
                if(setting.Key is "preset" or "auto")
                    current=lines.Where(x=>x.StartsWith(setting.Prefix+" ")&&x.EndsWith("(active)")).Select(x=>x[(setting.Prefix.Length+1)..].Split(' ')[0]).FirstOrDefault()??"";
                string hint=setting.Key switch{
                    "preset"=>"A preset may replace manual settings.",
                    "auto"=>"Run AMD automatic tuning. The driver selects the result.",
                    "reset"=>"Restore all GPU, VRAM, power and fan settings to factory values.",
                    "fan"=>"Each point gives °C and fan %. "+detail[detail.IndexOf("Range",StringComparison.Ordinal)..],
                    "zero"=>"Allow the fans to stop when the card is cool.",
                    "timing"=>"Choose a driver timing profile.",
                    _=>"Driver range "+detail[(detail.IndexOf("driver range",StringComparison.Ordinal)+13)..]
                };
                var label=Text(setting.Title,p.Text,13,true);
                string shown=setting.Key=="reset"?"":current+(setting.Unit==""?"":" "+setting.Unit);
                var group=Group(Line(label,Text(shown,p.Accent,12,true)),Copy(hint,p.Soft,12));
                var field=Field(p,setting.Title,false,160);
                if(!choice)field.Text=current;
                if(choice){
                    var optionsRow=Row();
                    foreach(string item in options){
                        string labelText=setting.Key=="auto"?item switch{"gpu"=>"GPU OC","vram"=>"VRAM OC",_=>"Undervolt"}:item;
                        optionsRow.Children.Add(Tap(p,labelText,()=>field.Text=item));
                    }
                    group.Children.Add(optionsRow);
                }
                var feedback=Copy("",p.Soft,12);feedback.Visibility=Visibility.Collapsed;
                void Feedback(string text,bool problem=false){
                    feedback.Text=text;feedback.Foreground=problem?p.Plot[1]:p.Plot[2];
                    feedback.Visibility=text==""?Visibility.Collapsed:Visibility.Visible;
                }
                var check=Tap(p,"Check",async ()=>{
                    if(preview||field.Text.Trim()=="")return;
                    group.IsEnabled=false;
                    try{
                        using var timer=CancellationTokenSource.CreateLinkedTokenSource(life.Token);
                        timer.CancelAfter(TimeSpan.FromSeconds(15));
                        await PcControl.Gpu(Tuning.Command(setting.Key,field.Text,false),timer.Token);
                        Feedback("Accepted by driver checks. No settings changed.");
                    }catch(Exception ex){Feedback(MapleLink.Problem(ex).Split('\n').Last().Trim(),true);}
                    finally{group.IsEnabled=true;}
                },false,"Check "+setting.Title,Lucide.Check);
                var apply=Tap(p,prefs.YoloMode?"Apply":"Review",async ()=>{
                    if(preview||field.Text.Trim()=="")return;
                    await RunDirect(Tuning.Command(setting.Key,field.Text,true));
                },true,"Apply "+setting.Title,prefs.YoloMode?Lucide.Play:Lucide.Eye);
                void Enable(){
                    check.IsEnabled=field.Text.Trim()!="";
                    apply.IsEnabled=check.IsEnabled&&field.Text.Trim()!=current;
                    apply.Opacity=apply.IsEnabled?1:.42;
                    check.Opacity=check.IsEnabled?1:.42;
                }
                Enable();field.TextChanged+=(_,_)=>{Feedback("");Enable();};
                if(setting.Key=="fan"){field.FontSize=13;group.Children.Add(Input(p,field));}
                var controls=Line(setting.Key=="fan"?new Border():Input(p,field),check,apply);
                controls.Margin=new Thickness(0,6,0,0);
                group.Children.Add(controls);group.Children.Add(feedback);
                var card=Frame(p,group,11,false);card.Margin=new Thickness(0,7,0,0);
                body.Children.Add(card);
            }
        }
    }

    StackPanel BenchmarkDetails(GpuBenchmark.Result result){
        var panel=Group();
        if(result.Samples?.Readings is {Length:>0} rows){
            panel.Children.Add(Line(Text("Sampled",p.Soft,11,true),Text("Average / peak",p.Soft,11,true)));
            int index=0;
            foreach(var metric in GpuBenchmark.Metrics){
                if(metric.AverageAndPeak(rows) is not {} summary)continue;
                var graph=new System.Windows.Shapes.Polyline{Width=66,Height=21,Stroke=p.Plot[index++%p.Plot.Length],
                    StrokeThickness=1.4,StrokeLineJoin=System.Windows.Media.PenLineJoin.Round,IsHitTestVisible=false};
                // Keep the same time axis for every trace. Leave gaps out of the chart.
                if(rows.Length>=2&&rows[^1].Ms>rows[0].Ms&&rows.All(x=>metric.Read(x)!=null)){
                    double peak=Math.Max(1,rows.Max(metric.Read)!.Value);
                    foreach(var row in rows)
                        graph.Points.Add(new Point(1+64d*(row.Ms-rows[0].Ms)/(rows[^1].Ms-rows[0].Ms),
                            19-17*metric.Read(row)!.Value/peak));
                }
                var numbers=Text(summary,p.Text,11.5);
                numbers.Width=146;numbers.TextAlignment=TextAlignment.Right;
                panel.Children.Add(Line(Text(metric.Name,p.Soft,11.5),graph,numbers));
            }
        }
        var detail=Copy(GpuBenchmark.Details(result,false),p.Text,12);
        detail.Margin=new Thickness(0,7,0,6);
        panel.Children.Add(detail);
        panel.Children.Add(Copy("Short run only. Sustained stability is untested.",p.Soft,11));
        return panel;
    }

    void MemoryPage(StackPanel body,string result){
        body.Children.Add(Frame(p,Group(Text("Installed memory",p.Text,14,true),
            Copy(result,p.Text,12),Copy("Configured rates from Windows firmware data.",p.Soft,12)),12));
        body.Children.Add(Caption(p,"PLAN  /  SYSTEM RAM"));
        var rate=Field(p,"Target DDR rate in MT/s",false,5);
        var fabric=Field(p,"Fabric clock in MHz",false,5);
        var timings=Field(p,"Primary timings",false,55);
        var voltage=Field(p,"DRAM voltage in mV",false,5);
        var output=Copy("Enter targets to prepare a reference for Ryzen Master.",p.Soft,12);
        var fields=new[]{("DDR rate · MT/s",rate),("Fabric · MHz",fabric),("DRAM · mV",voltage),("Timings · CL / RCDRD / RCDWR / RP / RAS",timings)};
        var settings=Group();
        foreach(var (name,box) in fields){settings.Children.Add(Caption(p,name));settings.Children.Add(Input(p,box));}
        settings.Children.Add(output);
        var copy=Tap(p,"Copy targets",()=>Put(string.Join("\n",fields.Where(x=>x.Item2.Text.Trim()!="").Select(x=>x.Item1+"  "+x.Item2.Text.Trim()))),icon:Lucide.Copy);
        copy.IsEnabled=false;
        foreach(var (_,field) in fields)field.TextChanged+=(_,_)=>{
            bool ok=fields.Take(3).All(x=>x.Item2.Text==""||int.TryParse(x.Item2.Text,out int n)&&n>0)&&
                (timings.Text==""||System.Text.RegularExpressions.Regex.IsMatch(timings.Text,@"^\d{1,3}(?:[ /-]+\d{1,3}){4}$"));
            copy.IsEnabled=ok&&fields.Any(x=>x.Item2.Text.Trim()!="");
            output.Text=!ok?"Use positive numbers and five timings separated by spaces.":
                int.TryParse(rate.Text,out int value)?$"Memory clock {value/2.0:0.#} MHz. Targets only. No stability check.":"Targets only. No settings applied.";
        };
        settings.Children.Add(copy);
        body.Children.Add(Frame(p,settings,12,false));
        body.Children.Add(Caption(p,"APPLY IN AMD RYZEN MASTER"));
        var launch=Tap(p,"Open Ryzen Master",async ()=>await RunDirect(new("pc_ram",new(){["action"]="open"})),true,icon:Lucide.ExternalLink);
        launch.IsEnabled=File.Exists(PcControl.RyzenMaster);
        body.Children.Add(Frame(p,Group(Copy("Copy your targets first. In Tuning → Workspace → RAM, review the settings and apply there. Changes may require a reboot. Maple cannot write your system RAM timings directly.",p.Soft,13),launch),12));
    }
}
