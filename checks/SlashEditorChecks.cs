using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace MapleBar;

internal sealed partial class MapleDesk
{
    // Run in a fresh test panel. File dialogs and confirmations are replaced,
    // but file I/O, UI wiring, selection state and undo use the production code.
    internal void CheckSlashEditor(Action<bool,string> test){
        var root=Directory.CreateTempSubdirectory("Maple-Edit-");
        string PathFor(string file)=>Path.Combine(root.FullName,file);
        string opened=PathFor("sample.py"),saved=PathFor("copy.py");
        var utf8=new UTF8Encoding(false);
        File.WriteAllText(opened,"one\ntwo\n",utf8);
        bool discard=false;
        editorPicker=save=>save?saved:opened;
        editorConfirm=_=>discard;
        var seen=new HashSet<string>();
        void Check(bool ok,string message)=>test(ok,"Editor "+message);
        void Run(string name,string arg=""){
            seen.Add(name);
            DispatchCommand(input,"/"+name+(arg==""?"":" "+arg));
        }
        try{
            OpenEditor();
            var pane=editors.GetValue(Thread,_=>throw new InvalidOperationException());
            var box=pane.Body;
            string Value()=>box.Text.ReplaceLineEndings("\n");
            void Load(string text,int offset=0,int length=0){
                box.Text=text.ReplaceLineEndings("\r\n");box.Select(offset,length);
            }
            Check(customPage&&content.Children.Contains(pane.View)&&CaptureEditorEdit()==null,"empty local document opens");
            Run("insert","one");
            Run("append"," two");
            Check(Value()=="one two","insert and append");
            Run("append","  end  ");Check(Value()=="one two  end  ","preserve spaces in command text");Run("undo");
            Run("blank");
            Check(Value()=="one two"&&!CanDiscardEditor(),"decline discarding edits");
            Run("open");
            Check(Value()=="one two","decline opening over edits");
            discard=true;
            var picker=editorPicker;
            editorPicker=_=>null;
            Run("saveas");Run("open");
            Check(Value()=="one two"&&!File.Exists(saved),"cancel open or save without changes");
            editorPicker=picker;
            Run("blank");
            Run("undo");
            Check(Value()==""&&pane.Notice.Text.Contains("Nothing"),"blank document has no previous undo");
            Run("open");Check(Value()=="one\ntwo\n","open UTF-8");
            Run("goto","2");Run("selectline");Check(box.SelectedText=="two","go to and select line");
            Run("uppercase");Check(Value()=="one\nTWO\n","selection uppercase");
            Run("undo");Check(Value()=="one\ntwo\n","undo edit");
            Run("redo");Check(Value()=="one\nTWO\n","redo edit");
            Run("saveas");Check(File.ReadAllBytes(saved).SequenceEqual(utf8.GetBytes("one\nTWO\n"))&&
                File.ReadAllText(opened)=="one\ntwo\n","save as preserves LF and original");
            Run("append","extra");Run("save");
            Check(File.ReadAllText(saved)=="one\nTWO\nextra","save current file");
            Run("insert","!");Run("revert");Check(Value()=="one\nTWO\nextra","revert from disk");
            File.WriteAllText(saved,"external");Run("append"," local");Run("save");
            Check(File.ReadAllText(saved)=="external"&&Value().EndsWith(" local")&&pane.Notice.Text.Contains("changed"),"reject external conflicts");
            var original=opened;opened=PathFor("unicode.txt");
            File.WriteAllText(opened,"π",Encoding.Unicode);
            Run("open");Run("append","Ω");Run("save");
            Check(File.ReadAllBytes(opened).SequenceEqual(Encoding.Unicode.Preamble.ToArray().Concat(Encoding.Unicode.GetBytes("πΩ"))),"preserve UTF-16 BOM");
            foreach(var invalid in new[]{".env.local","binary.txt","bad.txt"}){
                opened=PathFor(invalid);
                File.WriteAllBytes(opened,invalid=="bad.txt"?[0xc0,0xaf]:invalid=="binary.txt"?[0,1]:[65]);
                Run("open");Check(Value()=="πΩ"&&pane.Notice.Text!="","reject "+invalid+" without losing text");
            }
            opened=PathFor("mixed.txt");File.WriteAllText(opened,"one\r\ntwo\n");
            Run("open");Check(Value()=="πΩ"&&pane.Notice.Text.Contains("mixed"),"reject mixed line endings");
            opened=PathFor("large.txt");File.WriteAllBytes(opened,new byte[1024*1024+1]);
            Run("open");Check(Value()=="πΩ"&&pane.Notice.Text.Contains("1 MiB"),"refuse oversized files");
            opened=original;Run("open");
            void Submit(string command,string value){
                Run(command);
                var field=Strip.Descendants(content).OfType<TextBox>().Single(b=>b!=box);
                field.Text=value;
                DeskProbe.Click(content,"Apply");
            }
            Submit("goto","2");Check(box.CaretIndex==5,"line number prompt");
            Submit("find","one");Check(box.SelectedText=="one","find prompt");
            Submit("replace","one => zero");Check(Value()=="zero\ntwo\n","replace prompt");
            Run("revert");
            Run("goto","99");Check(pane.Notice.Text!=""&&box.CaretIndex==0,"reject bad line");
            Load("one two one");Run("find","one");
            Check(box.SelectionStart==0&&box.SelectedText=="one","find first");
            Run("findnext");Check(box.SelectionStart==8,"find next");
            Run("findnext");Check(box.SelectionStart==0,"wrap forward");
            Run("findprev");Check(box.SelectionStart==8,"wrap backward");
            Run("replace","one => three");Check(Value()=="one two three","replace selected match only");
            Load("red red");Run("replaceall","red => blue");Check(Value()=="blue blue","replace all");
            Run("selectall");Check(box.SelectedText==box.Text,"select all");
            Run("duplicate");Check(Value()=="blue blueblue blue","duplicate selection");
            Load("c\nb\na",3);Run("moveup");Check(Value()=="b\nc\na","move up");
            Run("movedown");Check(Value()=="c\nb\na","move down");
            Run("deleteline");Check(Value()=="c\na","delete a line");
            Run("duplicate");Check(Value()=="c\na\na","duplicate line");
            Load("first\n\nthird",7);Run("moveup");Check(Value()=="\nfirst\nthird","move a blank line");
            Run("deleteline");Check(Value()=="first\nthird","delete first line");
            Run("goto","2");Run("deleteline");Check(Value()=="first","delete last line");
            box.Text="a\nb";box.Select(0,2);Run("indent");Check(Value()=="    a\nb","LF-only pasted input");
            Load("one\ntwo\nthree",0,5);Run("indent");Check(Value()=="    one\ntwo\nthree","indent excludes the next line at the selection boundary");
            Run("outdent");Check(Value()=="one\ntwo\nthree","outdent");
            Run("selectall");Run("comment");Check(Value()=="# one\n# two\n# three","language comment prefix");
            Run("uncomment");Check(Value()=="one\ntwo\nthree","remove comments");
            Load("MIXED text");Run("lowercase");Check(Value()=="mixed text","lowercase");
            Run("titlecase");Check(Value()=="Mixed Text","title case");
            Load("b  \na\n\nb  \n");Run("trim");Check(Value()=="b\na\n\nb\n","trim line ends");
            Run("unblank");Check(Value()=="b\na\nb\n","remove blank lines");
            Run("unique");Check(Value()=="b\na\n","stable unique lines");
            Run("sort");Check(Value()=="a\nb\n","sort ascending");
            Run("sortdesc");Check(Value()=="b\na\n","sort descending");
            Load("c\n\nb\na",3,2);Run("sort");Check(Value()=="c\n\nb\na"&&pane.Notice.Text=="","sort a selected blank line");
            Load("c\nb\n\na",3,5);Run("sort");Check(Value()=="c\n\nb\na","sort a block ending in a blank line");
            Load("a,b,c");Run("split");Check(Value()=="a\nb\nc","split at delimiter");
            Run("join","|");Check(Value()=="a|b|c","join with separator");
            Load("{\"a\":1}");Run("json");Check(Value()=="{\n  \"a\": 1\n}","format JSON");
            Run("minify");Check(Value()=="{\"a\":1}","minify JSON");
            Load("{bad}");Run("json");Check(Value()=="{bad}"&&pane.Notice.Text!="","invalid JSON kept");
            const string duplicate="{\"x\":1,\"x\":2}";
            Load(duplicate);Run("minify");Check(Value()==duplicate&&pane.Notice.Text!="","do not lose duplicate JSON keys");
            Run("wrap");Check(box.TextWrapping==TextWrapping.Wrap,"word wrap on");
            Run("wrap");Check(box.TextWrapping==TextWrapping.NoWrap,"word wrap off");
            Load("one two\nthree");Run("stats");Check(pane.Notice.Text.Contains("2 lines · 3 words · 14 characters"),"document statistics");
            Load("alpha omega",6,5);
            var apply=CaptureEditorEdit()!;
            Home();OpenEditor();Check(EditorSelectionOrText()=="omega","reopen with selection");
            box.Select(0,0);
            Check(apply(this,"beta")&&Value()=="alpha beta"&&!apply(this,"oops"),"apply once at original selection and reject stale response");
            Run("undo");Check(Value()=="alpha omega","accepted edit is one undo");
            var pending=CaptureEditorEdit()!;Run("append","!");
            Check(!pending(this,"unwanted")&&Value()=="alpha omega!","reject after intervening changes");
            Load("safe secret",0,4);
            Run("share");
            Check(Thread.Attachment==""&&Thread.Messages.Count==0&&Strip.Descendants(content).OfType<TextBox>().Any(b=>b.IsReadOnly&&b.Text=="safe"),
                "share only previews selection before consent");
            DeskProbe.Click(content,"Attach to message");
            Check(Thread.Attachment=="safe"&&Thread.Messages.Count==0,"attach to composer without sending");
            Run("share");Check(pane.Notice.Text!=""&&Thread.Attachment=="safe","protect existing attachment");
            Detach();Load(new string('x',9001));Run("share");
            Check(pane.Notice.Text.Contains("9,000")&&Thread.Attachment=="","oversize sharing blocked");
            Load("project test",8,4);
            var provider=active;
            var edit=CaptureEditorEdit()!;
            SelectProvider(provider==Provider.REACH?Provider.Codex:Provider.REACH,false);
            try{Check(EditorSelectionOrText()==""&&!edit(this,"leak"),"provider isolation");}
            finally{SelectProvider(provider,false);}
            OpenEditor();Check(EditorSelectionOrText()=="test","return to editor after provider change");
            var reopened=new MapleDesk(bar,new Paint(BarTheme.MapleSunset),new Options{LastProvider=provider},history,true);
            try{
                reopened.OpenEditor();
                Check(reopened.EditorSelectionOrText()=="test","preserve selection on panel recreation");
                reopened.RunEditorCommand("selectall","");
                Check(reopened.EditorSelectionOrText()=="project test","preserve full text on panel recreation");
                var activePane=reopened.editors.GetValue(Thread,_=>throw new InvalidOperationException());
                Check(edit(reopened,"ready")&&activePane.Body.Text=="project ready","apply prior reply in reopened panel");
                reopened.RunEditorCommand("undo","");
                Check(activePane.Body.Text=="project test","undo reply in reopened panel");
            }finally{reopened.Close();}
            Check(EditorCommands.Count==40&&seen.SetEquals(EditorCommands.Select(x=>x.Name)),"all forty commands exercised");

            // Exercise all valid UTF-16 selection boundaries in small fixtures.
            // Editing a CRLF pair or an emoji in half is not a legal caret stop.
            Run("blank");
            int total=0;
            string? failed=null;
            string[] operations=["duplicate","deleteline","moveup","movedown","indent","outdent","comment","uncomment",
                "uppercase","lowercase","titlecase","sort","sortdesc","unique","trim","unblank","join","split","insert","append","selectline"];
            foreach(var text in new[]{"","a","\r\n","a\r\nb","a\r\n\r\nb","\r\nabc\r\n\r\n","д\r\n🌻\r\nz"}){
                bool Valid(int i)=>i==text.Length||(text[i]!='\n'&&!char.IsLowSurrogate(text[i]));
                for(int start=0;start<=text.Length;start++)for(int end=start;end<=text.Length;end++){
                    if(!Valid(start)||!Valid(end))continue;
                    foreach(string op in operations){
                        Load(text,start,end-start);
                        Run(op,op is "insert" or "append"?"X":"");
                        bool error=pane.Notice.Text!="";
                        if(box.Text!=text)Run("undo");
                        if(error||box.Text!=text)failed??=$"/{op} at {start}..{end}";
                        total++;
                    }
                }
            }
            Check(total==1701&&failed==null,$"{total} selection and undo cases {failed}".TrimEnd());
            Run("blank");Home();
        }finally{
            editorPicker=null;editorConfirm=null;
            foreach(var f in root.GetFiles())f.Delete();
            root.Delete();
        }
    }
}
