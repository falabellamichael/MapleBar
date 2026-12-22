using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static MapleBar.MapleControls;
using static MapleBar.Ui;

namespace MapleBar;

internal sealed partial class MapleDesk
{
    Func<CancellationToken,Task<ToolSpec[]>> loadTools=DesktopTools.Catalog;
    Func<Provider,CancellationToken,Task<Catalog>> loadModels=(key,token)=>MapleLink.Models(key,token);
    async void RefreshTools()
    {
        if(preview)return;
        await RefreshTools(life.Token);
    }
    async Task RefreshTools(CancellationToken token)
    {
        using var source=CancellationTokenSource.CreateLinkedTokenSource(token);
        source.CancelAfter(TimeSpan.FromSeconds(12));
        try{tools=await loadTools(source.Token);}
        catch(Exception){/* Keep the last known catalog if the bridge is temporarily offline. */}
    }
    async void LoadModels(bool force=false)
    {
        if(running!=null)return;
        int request=++loading;
        var key=active;
        if(preview)return;
        if(force)RefreshTools();
        if(!force&&catalogs.TryGetValue(key,out var cached)&&cached.Models.Length>0){
            State(cached.Issue==null?"Ready":"Check",cached.Issue!=null);return;
        }
        State("Loading");
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(life.Token);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        Catalog catalog;
        try{catalog=await loadModels(key,timeout.Token);}
        catch(Exception e){catalog=new([],MapleLink.Problem(e));}
        if(life.IsCancellationRequested||request!=loading||key!=active)return;
        ApplyCatalog(catalog);
        stateText.ToolTip=catalog.Issue;
        if(running==null)State(catalog.Issue==null?"Ready":key==Provider.Cohere?"Add key":"Check",catalog.Issue!=null);
    }
    void ApplyCatalog(Catalog catalog)
    {
        if(catalog.Issue!=null&&catalog.Models.Length==0&&catalogs.TryGetValue(active,out var prior))
            catalog=catalog with {Names=prior.Names};
        catalogs[active]=catalog;
        if(running==null&&catalog.Models.Length!=0&&!catalog.Models.Contains(Model)){
            prefs.Models[active]=active==Provider.REACH&&Model=="qwen4-35b"&&catalog.Models.Contains(NemotronSession.ModelId)
                ?NemotronSession.ModelId:catalog.Models[0];
            SavePrefs();
        }
        RefreshModelLabels();
        if(catalog.Models.Length!=0)refreshModelList?.Invoke();
    }
    Action<bool>? refreshMode;
    void SetYolo(bool enabled)
    {
        if(enabled&&(running!=null||dialog))return;
        if(!enabled&&prefs.YoloMode)running?.Cancel();
        prefs.YoloMode=enabled;
        bool saved=true;
        if(!preview){
            try{prefs.Save();}
            catch(Exception){
                prefs.YoloMode=false;saved=false;
                State("Save failed",true);
            }
        }
        yoloBadge.Visibility=prefs.YoloMode?Visibility.Visible:Visibility.Collapsed;
        if(saved)State(enabled?"YOLO on":"Review on");
        if(!customPage&&running==null&&Thread.Messages.Count==0)Home();
        refreshMode?.Invoke(saved);
    }
    internal void Connections()
    {
        if(running!=null)return;
        var page=PageView("Maple AI settings");
        var fitNote=Copy("Realign the bars and panel with your screen.",p.Soft,13);
        var refit=Tap(p,"Refit Maple",()=>{
            bar.Refit();
            var work=ShellEdge.Primary().Work;
            fitNote.Text=$"Space for apps\n{work.Width} × {work.Height} px";
        },icon:Lucide.RefreshCw);
        var fitCard=Frame(p,Line(fitNote,refit),10);
        fitCard.Margin=new Thickness(0,0,0,10);
        page.Children.Add(fitCard);
        var mode=new Border{Margin=new Thickness(0,0,0,10)};
        page.Children.Add(mode);
        void ModeCard(bool saved=true){
            bool on=prefs.YoloMode;
            var toggle=Tap(p,on?"Turn off":"Turn on",()=>SetYolo(!on),true,
                on?"Disable YOLO mode":"Enable YOLO mode",on?Lucide.ShieldCheck:Lucide.Zap);
            var name=WithIcon(new ChatIcon(Lucide.Zap,p.Accent,18),Text("YOLO mode",p.Text,16,true));
            var status=Text(on?"ON   ·   Auto-approve all":"OFF   ·   Review actions",on?p.Plot[1]:p.Soft,11,true);
            var explanation=Copy("When on, Maple can run PowerShell, change GPU or VRAM settings, send mail and delete items without asking. AI-requested tool results may share private data with the model. Applies to new requests in all chats.",p.Text,13);
            explanation.Margin=new Thickness(0,9,0,2);
            var group=Group(Line(Group(name,status),toggle),explanation);
            if(!saved)group.Children.Add(Copy("Off for this session. Could not save the change.",p.Plot[1],12,true));
            else if(on)group.Children.Add(Copy("Stop ends the current task. Tap YOLO in the header to switch back to review.",p.Soft,12));
            var card=Frame(p,group,13);
            if(on)card.BorderBrush=p.Plot[1];
            mode.Child=card;
        }
        ModeCard();
        var discordCard=new Border();
        page.Children.Add(discordCard);
        void Replies(){
            bool on=prefs.DiscordReplies;
            var name=WithIcon(new ChatIcon(Lucide.MessagesSquare,p.Accent,18),Text("Discord",p.Text,16,true));
            var status=Copy("",p.Plot[2],12,true);
            status.SetBinding(TextBlock.TextProperty,new System.Windows.Data.Binding(nameof(DiscordLink.Status)){Source=bar.Discord});
            var toggle=Tap(p,on?"Turn off":"Turn on",()=>{
                if(preview)return;
                prefs.DiscordReplies=!on;
                try{prefs.Save();}
                catch(Exception){prefs.DiscordReplies=on;State("Save failed",true);return;}
                bar.Discord.Sync();Replies();
            },!on,on?"Disable Discord replies":"Enable Discord replies",on?Lucide.Square:Lucide.Play);
            toggle.IsEnabled=bar.Discord.Paired;
            var help=Copy("REACH Studio answers your DMs and @mentions using the selected model. Public web only. Model usage applies.",p.Soft,12);
            help.Margin=new Thickness(0,7,0,5);
            var examples=Copy("Try !status, !new, !search or !fetch in Discord. In Maple, try “Discord channels” or “Discord read #general”.",p.Soft,12);
            discordCard.Child=Frame(p,Group(Line(name,toggle),status,help,examples),12);
        }
        Replies();
        page.Children.Add(Caption(p,"THIS PC"));
        var local=Group(WithIcon(new ChatIcon(Lucide.Headphones,p.Accent),Text("Spotify Connect",p.Text,13,true)),
            Copy(SpotifyLink.Installed?"Try “pause Spotify” or “play Selkies on Spotify”. Spotify volume controls the Windows mixer on this PC. Spotify devices shows each player’s Connect level.":"OpenCode Spotify connector is missing.",p.Soft,13),
            Caption(p,"WINDOWS  /  "+(System.IO.File.Exists(PcControl.GpuPath)?"AMD ADLX":"GPU HELPER MISSING")),
            Copy("Control windows, speakers and Radeon tuning. Type /ps followed by a command to run it locally as your Windows user.",p.Soft,13),
            Tap(p,"Hardware tuning",()=>Hardware(),icon:Lucide.SlidersHorizontal));
        page.Children.Add(Frame(p,local,12));
        page.Children.Add(Caption(p,"CONNECTIONS"));
        void Info(string name,string hint){
            var glyph=Enum.TryParse<Provider>(name,out var provider)?ProviderIcon(provider):Lucide.Wrench;
            var block=Group(WithIcon(new ChatIcon(glyph,p.Accent),Text(name,p.Text,13,true)),Copy(hint,p.Soft,13));
            var tile=Frame(p,block,12);tile.Margin=new Thickness(0,0,0,7);
            page.Children.Add(tile);
        }
        string Label(Provider key,string fallback)=>catalogs.TryGetValue(key,out var c)?
            c.Issue??$"{c.Models.Length} chat models available":fallback;
        Info("REACH",Label(Provider.REACH,"Uses your OpenCode REACH subscription."));
        Info("Codex",Label(Provider.Codex,"Uses your signed-in Vivaldi chat adapter."));
        Info("Devin",Label(Provider.Devin,"Uses the Devin CLI through the Vivaldi chat adapter."));
        Info("PC tools",$"{tools.Length} actions available. File pickers and note or event editors still need your input.");
        page.Children.Add(Tap(p,"Reconnect Vivaldi tabs",WakeBrowser,icon:Lucide.Link));
        page.Children.Add(Caption(p,"Cohere API key",Lucide.KeyRound));
        var note=Copy(MapleLink.HasCohere?"Connected key available. Enter a replacement below.":"Enter a key from your Cohere dashboard.",p.Soft,13);
        note.Margin=new Thickness(0,0,0,8);page.Children.Add(note);
        var secret=new PasswordBox{Background=Brushes.Transparent,CaretBrush=p.Accent,Foreground=p.Text,Padding=new Thickness(3),
            BorderThickness=new Thickness(0),MaxLength=500,FontSize=15};
        System.Windows.Automation.AutomationProperties.SetName(secret,"Cohere API key");
        page.Children.Add(Input(p,secret));
        var actions=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,9,0,10)};
        actions.Children.Add(Tap(p,"Verify and save",async ()=>{
            if(preview)return;
            actions.IsEnabled=false;
            using var timeout=CancellationTokenSource.CreateLinkedTokenSource(life.Token);
            timeout.CancelAfter(TimeSpan.FromSeconds(25));
            try{
                var cat=await MapleLink.ConnectCohere(secret.Password,timeout.Token);
                secret.Clear();catalogs[Provider.Cohere]=cat;
                if(!cat.Models.Contains(prefs.Models.GetValueOrDefault(Provider.Cohere,MapleLink.Default(Provider.Cohere))))
                    prefs.Models[Provider.Cohere]=cat.Models[0];
                SelectProvider(Provider.Cohere);
            }catch(Exception ex){note.Text=MapleLink.Problem(ex);}
            finally{secret.Clear();actions.IsEnabled=true;}
        },true,icon:Lucide.Save));
        if(MapleLink.HasCohere)actions.Children.Add(Tap(p,"Forget saved key",()=>{
            if(preview)return;
            try{MapleLink.ForgetCohere();catalogs.Remove(Provider.Cohere);Connections();if(active==Provider.Cohere)LoadModels(true);}
            catch(Exception e){note.Text=MapleLink.Problem(e);}
        },icon:Lucide.Trash));
        page.Children.Add(actions);
        page.Children.Add(Copy("Maple checks the key with Cohere and protects it with your Windows account. Chats are held in memory until you clear them or quit Maple Bar.",p.Soft,12));
        var refresh=Tap(p,"Refresh connection",()=>{Home();LoadModels(true);},icon:Lucide.RefreshCw);
        refresh.Margin=new Thickness(0,10,0,0);page.Children.Add(refresh);
        ContentView(Scroll(page),true);
        refreshMode=ModeCard;
    }
    async void WakeBrowser(){
        if(preview||running!=null)return;
        try{
            dialog=true;State("Connecting");
            Vivaldi.Wake();
            using var limit=CancellationTokenSource.CreateLinkedTokenSource(life.Token);
            limit.CancelAfter(TimeSpan.FromSeconds(22));
            await Task.Delay(1400,limit.Token);
            await MapleLink.Call("vivaldi_list_tabs",new(),limit.Token);
            State("Ready");Home();
        }catch(Exception e){if(!life.IsCancellationRequested)Error(MapleLink.Problem(e));}
        finally{dialog=false;}
    }
}
