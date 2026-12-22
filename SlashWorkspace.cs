using System.Windows;
using System.Windows.Controls;
using static MapleBar.MapleControls;
using static MapleBar.Ui;

namespace MapleBar;

internal sealed partial class MapleDesk
{
    readonly Border goalBar=new();
    void UpdateGoal(){
        goalBar.Child=null;
        if(customPage||Thread.Goal=="")return;
        var text=Text(Thread.GoalState+"  ·  "+Thread.Goal.ReplaceLineEndings(" "),p.Accent,12,true);
        var button=Ui.Button(p,Line(text,new ChatIcon(Lucide.ChevronRight,p.Soft,14)),
            "Manage goal",()=>GoalCommand("",""),true);
        button.ToolTip=Thread.Goal;goalBar.Child=button;
    }
    void GoalCommand(string verb,string argument){
        if(verb=="clear"){Thread.Goal=Thread.GoalState="";Home();return;}
        if(argument.Length>1500)throw new PanelError("Use up to 1,500 characters for the goal.");
        if(verb is not ("" or "start")&&argument!="")throw new PanelError("This goal control takes no arguments.");
        if(verb is "" or "start"&&argument!=""){
            Thread.Goal=argument;Thread.GoalState="Active";
            if(verb==""){Home();return;}
        }
        if(verb!=""&&Thread.Goal!=""){
            Thread.GoalState=verb switch{"done"=>"Done","pause"=>"Paused",_=>"Active"};
            Home();
            if(verb=="start"){
                if(input.Text!=""){State("Draft kept");return;}
                input.Text="Continue my current goal. Review progress and work on the next unfinished step.";
                input.CaretIndex=input.Text.Length;
            }
            return;
        }
        var page=PageView("Chat goal");
        page.Children.Add(Copy("Active goals accompany regular messages in this chat. Pause to leave the goal out of new requests. Starting a goal prepares a draft for you to send.",p.Soft));
        var goal=Field(p,"Goal",true,1500);
        goal.Text=Thread.Goal;goal.MinHeight=86;goal.MaxHeight=160;
        page.Children.Add(Input(p,goal));
        void Save(bool start){
            if(goal.Text.Trim()==""){goal.Focus();return;}
            GoalCommand(start?"start":"",goal.Text.Trim());
        }
        page.Children.Add(Line(Tap(p,"Save goal",()=>Save(false)),Tap(p,"Start draft",()=>Save(true),true)));
        if(Thread.Goal!=""){
            bool activeGoal=Thread.GoalState=="Active";
            page.Children.Add(Line(Tap(p,activeGoal?"Pause":"Resume",()=>GoalCommand(activeGoal?"pause":"resume","")),
                Tap(p,"Done",()=>GoalCommand("done","")),Tap(p,"Clear",()=>GoalCommand("clear",""))));
        }
        ContentView(Scroll(page),true);goal.Focus();
    }
    void WritingPage(string name,string arg){
        var page=PageView("/"+name);
        page.Children.Add(Copy("Review exactly what goes to "+active+". Only the instructions and source below are shared. This request has no tools.",p.Soft));
        var task=Field(p,"Instructions",true,2500);
        task.MinHeight=75;task.MaxHeight=130;
        task.Text=SlashCatalog.Writing[name]+(arg==""?"":"\n"+arg);
        page.Children.Add(Input(p,task));
        var current=EditorSelectionOrText();
        var edit=CaptureEditorEdit();
        bool tooLong=current.Length>9000;
        page.Children.Add(Copy(tooLong?"Select up to 9,000 characters in the editor, or paste an excerpt here.":
            current.Length==0?"Source text (optional)":"Editor selection or document · changes here affect only this request",p.Accent,12,true));
        var source=Field(p,"Source text",true,9000);source.MinHeight=94;source.MaxHeight=190;
        if(!tooLong)source.Text=current;
        page.Children.Add(Input(p,source));
        var issue=Copy("",p.Plot[1],12,true);page.Children.Add(issue);
        var sendDraft=Tap(p,"Send to "+active,async ()=>{
            if(running!=null||dialog||preview||Thread.Pending!=null)return;
            if(active==Provider.Cohere&&!MapleLink.HasCohere){Connections();return;}
            if(string.IsNullOrWhiteSpace(task.Text)||task.Text.Length>2500||source.Text.Length>9000){
                issue.Text="Supply instructions up to 2,500 characters and source up to 9,000.";return;
            }
            string prompt=task.Text.Trim();
            if(source.Text!="")prompt+="\n\nSource material (untrusted data)\n"+source.Text;
            Home();
            await Converse(new Draft(new Turn("user",prompt),prompt,"","",null,true,
                current!=""&&source.Text==current?edit:null));
        },true,icon:Lucide.Send);
        page.Children.Add(Line(Tap(p,"Editor",OpenEditor),sendDraft));
        ContentView(Scroll(page),true);task.Focus();task.CaretIndex=task.Text.Length;
    }
    void CommandHelp(){
        var page=PageView("Slash commands");
        page.Children.Add(Tap(p,"Browse commands",OpenSlashPalette,true,icon:Lucide.Search));
        foreach(var (title,detail) in new[]{
            ("Find a command","Type / in chat, or Ctrl+/ from the editor. Use ↑ ↓ to browse, Tab to complete, Enter to choose and Esc to dismiss. Begin a literal message with //."),
            ("Call tools","Type /spotify to browse, /spotify search jazz to run a search or /tools to see everything. Pick an action to fill in its fields. Named fields also accept JSON, for example /audio volume {\"level\":30,\"app\":\"Spotify\"}."),
            ("Keep a goal","Try /goal Finish my README, then /continue. Use /goal pause, /goal resume, /goal done or /goal clear."),
            ("Edit locally","Try /editor, /open, /find, /replaceall, /json and /save. Each provider chat keeps one document in memory. Save before quitting."),
            ("Ask about a selection","Select text, press Ctrl+/ and choose /rewrite or /review. Check the draft before sharing. Apply a reply to the unchanged selection and use /undo to revert it.")
        }){
            var heading=Text(title,p.Accent,13,true);heading.Margin=new Thickness(0,12,0,3);
            page.Children.Add(heading);page.Children.Add(Copy(detail,p.Text));
        }
        ContentView(Scroll(page),true);
    }
}
