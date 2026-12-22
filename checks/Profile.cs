using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace MapleBar;
internal sealed partial class Strip
{
    // Explicit, read-only integration test. Use an offscreen WPF host, exercise the
    // real Loaded/worker path, and only print counts. No private screenshots.
    internal void CheckProfile()
    {
        Opacity=0;IsHitTestVisible=false;Left=-30000;Top=-30000;
        Width=338;Height=660;
        Loaded+=async (_,_)=>{
            try{
                bool passed=true;
                foreach(var (page,name) in new[]{(Page.Notes,"Vivaldi Notes"),(Page.Tasks,"Vivaldi Tasks"),
                    (Page.Events,"Calendar"),(Page.Events,"Side calendar")}){
                    bool full=name=="Side calendar";
                    var today=DateTime.Today;
                    var watch=Stopwatch.StartNew();
                    var snapshot=await Task.Run(()=>Organizer.Read(page,today));
                    var ms=watch.Elapsed.TotalMilliseconds;
                    var rows=VisibleEntries(page,snapshot,today,null,false,DateTime.Now);
                    if(full){Width=MapleDesk.DefaultPanelWidth;Height=SystemParameters.WorkArea.Height;}
                    FrameworkElement box=full?SideCalendar(Height,null):PanelFor(name);
                    Content=box;
                    bool Has(string value)=>Descendants(box).OfType<TextBlock>().Any(x=>x.Text==value);
                    Button? ButtonNamed(string text)=>Descendants(box).OfType<Button>().FirstOrDefault(b=>AutomationProperties.GetName(b)==text);
                    watch.Restart();
                    do{
                        await Task.Delay(12);
                        box.UpdateLayout();
                    }while((!box.IsLoaded||Has("Reading Vivaldi…")||ButtonNamed("Refresh")==null)&&watch.ElapsedMilliseconds<4000);
                    var cap=full?Math.Clamp((int)((Height-640)/54),5,24):page==Page.Events?3:5;
                    bool ok=snapshot.Error==null&&ButtonNamed("Refresh")!=null&&!Has("Reading Vivaldi…")&&
                        rows.Take(cap).All(e=>ButtonNamed(e.Title)!=null);
                    int complete=snapshot.Items.Count(e=>e.Done);
                    if(page==Page.Tasks&&complete>0){
                        var b=ButtonNamed($"Show completed  ({complete})");
                        b?.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        box.UpdateLayout();
                        ok&=b!=null&&snapshot.Items.Where(e=>e.Done).Take(cap).All(e=>ButtonNamed(e.Title)!=null);
                    }
                    if(rows.Count==0&&page!=Page.Tasks)ok&=Has(page==Page.Notes?"No saved notes":"Nothing in the next six weeks");
                    Console.WriteLine($"{name} rows={rows.Count} completed={complete} read={ms:F1}ms asyncPanel={ok}");
                    passed&=ok;
                }
                Environment.ExitCode=passed?0:1;
            }catch(Exception ex){
                Console.WriteLine($"Profile check failed ({ex.GetType().Name})");
                Environment.ExitCode=2;
            }finally{
                sensors.Dispose();
                Close();
            }
        };
        Application.Current.Run(this);
    }
}
