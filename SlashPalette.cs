using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using static MapleBar.MapleControls;
using static MapleBar.Ui;

namespace MapleBar;

internal sealed partial class MapleDesk
{
    SlashCatalog? slashCatalog;
    SlashCatalog Commands=>slashCatalog??=new SlashCatalog([..available,CurrentWeather.Spec]);
    ToolSpec? FindCommandSpec(string name)=>name==CurrentWeather.Spec.Name?CurrentWeather.Spec:available.FirstOrDefault(x=>x.Name==name);

    Border? slashMenu;
    TextBox? slashBox;
    StackPanel optionsList=new();
    TextBlock optionCount=new();
    SlashEntry[] matches=[];
    int selection;
    bool moved;
    WeakReference<IInputElement>? priorFocus;

    void CloseCommands(bool restore=false){
        if(slashMenu!=null)content.Children.Remove(slashMenu);
        slashMenu=null;slashBox=null;matches=[];optionsList.Children.Clear();
        if(restore&&priorFocus!=null&&priorFocus.TryGetTarget(out var previous))Keyboard.Focus(previous);
        priorFocus=null;
    }
    void OpenSlashPalette()=>OpenSlashPalette("/");
    void OpenSlashPalette(string start){
        if(running!=null||dialog||PageKind!=Emblem.Assistant)return;
        if(Thread.Pending!=null){Home();State("Review action",true);return;}
        CloseCommands();
        if(Keyboard.FocusedElement is {} focus)priorFocus=new(focus);
        var box=Field(p,"Find a command",false,11000);
        box.TextChanged+=(_,_)=>ShowCommands(box);
        box.Text=start;box.CaretIndex=start.Length;box.Focus();
    }
    void ShowCommands(TextBox box){
        var query=box.Text.TrimStart();
        bool inline=box==input;
        if(inline&&(!query.StartsWith('/')||query.StartsWith("//")||Thread.Pending!=null)){
            CloseCommands();return;
        }
        var entry=Commands.Resolve(query,out var argument);
        if(inline&&entry!=null&&!SlashCatalog.Group(entry.Path)&&argument!=""){
            CloseCommands();return;
        }
        if(slashBox!=box){
            if(slashBox!=null)CloseCommands();
            slashBox=box;
            optionsList=new();
            optionCount=new(){FontFamily=Paint.Sans,FontSize=11};
            var panel=new DockPanel();
            var top=new StackPanel();
            var cap=Line(optionCount,Text("↑ ↓   Tab   Esc",p.Soft,11),
                IconButton(p,Lucide.X,"Dismiss commands",()=>CloseCommands(true)));
            optionCount.Foreground=p.Accent;
            top.Children.Add(cap);
            if(!inline)top.Children.Add(Input(p,box));
            DockPanel.SetDock(top,Dock.Top);panel.Children.Add(top);
            // Retain the list across keystrokes and materialize rows in small batches.
            var scroll=Scroll(optionsList);
            scroll.ScrollChanged+=(_,e)=>{
                if(e.VerticalChange>0&&scroll.ScrollableHeight-e.VerticalOffset<65)AppendCommands();
            };
            panel.Children.Add(scroll);
            slashMenu=Frame(p,panel,7,false,13);
            slashMenu.VerticalAlignment=VerticalAlignment.Bottom;
            slashMenu.MaxHeight=inline?301:380;
            content.Children.Add(slashMenu);
        }
        matches=Commands.Search(query).ToArray();
        if(!inline&&entry!=null&&!SlashCatalog.Group(entry.Path)&&argument!="")matches=[entry];
        optionCount.Text=matches.Length+"  ·  "+(entry?.Path=="tools"?"All tools":
            entry!=null&&SlashCatalog.Group(entry.Path)?"/"+entry.Path:"Commands");
        optionsList.Children.Clear();selection=0;moved=false;
        if(optionsList.Parent is ScrollViewer list)list.ScrollToTop();
        if(matches.Length==0){
            string help=entry!=null&&SlashCatalog.Group(entry.Path)&&argument==""?
                "No actions connected. Check the bridge, then use /refresh.":"No match. Try /tools or /help.";
            optionsList.Children.Add(Copy(help,p.Soft,12));
        }else AppendCommands();
    }
    void AppendCommands(){
        int end=Math.Min(matches.Length,optionsList.Children.Count+12);
        for(int i=optionsList.Children.Count;i<end;i++){
            var item=matches[i];
            string name="/"+item.Path;
            var badge=Text(SlashCatalog.Group(item.Path)?"Browse  ›":item.Tool is {} action?
                action.Confirm||!prefs.YoloMode?"Review":"Open":item.Section,p.Soft,10.5,true);
            var label=Line(Text(name,p.Text,13,true),badge);
            var detail=Text(item.Hint.ReplaceLineEndings(" "),p.Soft,11.5);
            var tile=new Border{Child=Group(label,detail),CornerRadius=new CornerRadius(8),Padding=new Thickness(8,4,8,4),
                Background=i==selection?p.Hover:Brushes.Transparent};
            var button=Ui.Button(p,tile,name,()=>ChooseCommand(item),true);
            button.ToolTip=item.Hint;button.Height=47;button.Padding=new Thickness(0);
            button.Focusable=false;optionsList.Children.Add(button);
        }
    }
    void FillCommand(string text){
        if(slashBox is not {} box)return;
        box.Text=text;box.CaretIndex=text.Length;box.Focus();
    }
    void ChooseCommand(SlashEntry item){
        if(slashBox is not {} box)return;
        if(SlashCatalog.Group(item.Path)){FillCommand("/"+item.Path+" ");return;}
        string current=box.Text.TrimStart();
        var chosen=Commands.Resolve(current,out _);
        DispatchCommand(box,chosen==item?current:"/"+item.Path,true);
    }
    bool CommandKey(Key key,ModifierKeys mods){
        if(key is Key.OemQuestion or Key.Divide&&mods==ModifierKeys.Control){
            if(slashBox==null)OpenSlashPalette();else CloseCommands(true);
            return true;
        }
        if(slashBox is not {} box||mods!=ModifierKeys.None)return false;
        if(key==Key.Escape){CloseCommands(true);return true;}
        if(key==Key.Enter){
            if(moved&&matches.Length>0)ChooseCommand(matches[selection]);
            else if(box==input){if(!preview)Submit();}
            else DispatchCommand(box,box.Text,true);
            return true;
        }
        if(matches.Length==0)return false;
        if(key==Key.Tab){
            var item=matches[selection];
            FillCommand("/"+item.Path+" ");return true;
        }
        if(key is not (Key.Down or Key.Up))return false;
        ((Border)((Button)optionsList.Children[selection]).Content).Background=Brushes.Transparent;
        moved=true;selection=(selection+(key==Key.Down?1:matches.Length-1))%matches.Length;
        while(selection>=optionsList.Children.Count)AppendCommands();
        var selected=(Button)optionsList.Children[selection];
        ((Border)selected.Content).Background=p.Hover;
        selected.BringIntoView();return true;
    }
}
