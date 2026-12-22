using Microsoft.Win32;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using static MapleBar.MapleControls;
using static MapleBar.Ui;

namespace MapleBar;

internal sealed partial class MapleDesk
{
    internal static IReadOnlyList<(string Name,string Hint)> EditorCommands {get;}=[
        ("blank","Start a new local document"),
        ("open","Open a UTF text or source file"),
        ("save","Save the current document"),
        ("saveas","Save a copy at a new location"),
        ("revert","Restore the last saved text"),
        ("undo","Undo the last edit"),
        ("redo","Restore an undone edit"),
        ("find","Find exact text · /find phrase"),
        ("findnext","Find the next occurrence"),
        ("findprev","Find the previous occurrence"),
        ("replace","Replace once · /replace old => new"),
        ("replaceall","Replace throughout · /replaceall old => new"),
        ("goto","Jump to a line · /goto 12"),
        ("selectall","Select the entire document"),
        ("selectline","Select the current line"),
        ("duplicate","Duplicate selected text or current line"),
        ("deleteline","Remove the current or selected lines"),
        ("moveup","Move lines up one position"),
        ("movedown","Move lines down one position"),
        ("indent","Indent lines by four spaces"),
        ("outdent","Remove one level of indentation"),
        ("comment","Comment lines · optional prefix such as #"),
        ("uncomment","Remove one line comment prefix"),
        ("uppercase","Uppercase selection or document"),
        ("lowercase","Lowercase selection or document"),
        ("titlecase","Capitalize words in selection or document"),
        ("sort","Sort selected lines or document A to Z"),
        ("sortdesc","Sort selected lines or document Z to A"),
        ("unique","Keep the first copy of each line"),
        ("trim","Trim whitespace at line ends"),
        ("unblank","Remove whitespace-only lines"),
        ("join","Join lines with spaces or a separator"),
        ("split","Split on a delimiter · default comma"),
        ("json","Format JSON selection or document"),
        ("minify","Compact JSON selection or document"),
        ("wrap","Toggle visual word wrapping"),
        ("stats","Count lines, words and characters"),
        ("insert","Insert text at the selection"),
        ("append","Add text at the document end"),
        ("share","Preview the selection or document before attaching")
    ];

    // Keep text separate from chat turns and provider prompts. Only the model
    // survives a panel or theme change. Never retain the old UI in a chat.
    sealed class EditorBuffer
    {
        internal string Text="",Saved="",FileName="",Query="",Eol="\r\n";
        internal int Start,Length,Revision;
        internal bool Wrap;
        internal Encoding Encoding=new UTF8Encoding(false,true);
        internal byte[]? Original;
        internal bool Dirty=>Text!=Saved;
        internal string Name=>FileName==""?"Untitled":Path.GetFileName(FileName);
        // WPF does not record every programmatic SelectedText change. Keep a
        // bounded history for both typed changes and whole editor commands.
        internal sealed record Snapshot(string Text,int Start,int Length);
        internal readonly List<Snapshot> Undo=[],Redo=[];
        internal void Push(List<Snapshot> list){
            list.Add(new(Text,Start,Length));
            while(list.Count>100||list.Sum(e=>e.Text.Length)>4*1024*1024)list.RemoveAt(0);
        }

        static void CheckPath(string path){
            if(Path.GetFileName(path).StartsWith(".env",StringComparison.OrdinalIgnoreCase)||
                Path.GetExtension(path).ToLowerInvariant() is ".pem" or ".key" or ".pfx" or ".dpapi")
                throw new PanelError("Choose a file without private keys or credentials.");
        }
        internal static EditorBuffer Read(string path){
            CheckPath(path);
            if(new FileInfo(path).Length>1024*1024)throw new PanelError("Choose a text file up to 1 MiB.");
            var bytes=File.ReadAllBytes(path);
            Encoding[] formats=[new UTF32Encoding(false,true,true),new UTF32Encoding(true,true,true),
                new UnicodeEncoding(false,true,true),new UnicodeEncoding(true,true,true),new UTF8Encoding(true,true)];
            var encoding=formats.FirstOrDefault(e=>bytes.AsSpan().StartsWith(e.Preamble))??new UTF8Encoding(false,true);
            var raw=encoding.GetString(bytes.AsSpan(encoding.Preamble.Length));
            if(raw.Contains('\0'))throw new PanelError("Choose a text file.");
            var normalized=raw.ReplaceLineEndings("\r\n");
            string eol=raw.Contains("\r\n")?"\r\n":raw.Contains('\n')?"\n":raw.Contains('\r')?"\r":"\r\n";
            if(normalized.ReplaceLineEndings(eol)!=raw)
                throw new PanelError("This file has mixed line endings. Normalize them before editing in Maple.");
            return new(){Text=normalized,Saved=normalized,FileName=path,Original=bytes,Encoding=encoding,Eol=eol};
        }
        internal void Save(string path){
            CheckPath(path);
            var content=Text.ReplaceLineEndings(Eol);
            if(Encoding.GetByteCount(content)+Encoding.Preamble.Length>1024*1024)
                throw new PanelError("Reduce this document to 1 MiB before saving.");
            byte[] bytes=[..Encoding.Preamble,..Encoding.GetBytes(content)];
            bool sameFile=FileName.Equals(path,StringComparison.OrdinalIgnoreCase);
            bool existed=File.Exists(path);
            if(sameFile&&(!existed||new FileInfo(path).Length!=Original!.Length||!File.ReadAllBytes(path).AsSpan().SequenceEqual(Original)))
                throw new PanelError("The file changed on disk. Use Save as to keep your edits separately.");
            var temp=Path.Combine(Path.GetDirectoryName(path)!,Path.GetRandomFileName());
            var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None);
            try{
                using(output)output.Write(bytes);
                if(existed)File.Replace(temp,path,null);
                else File.Move(temp,path);
            }finally{if(File.Exists(temp))File.Delete(temp);}
            Saved=Text;FileName=path;Original=bytes;
        }
    }

    static readonly ConditionalWeakTable<ThreadState,EditorBuffer> documents=new();
    readonly ConditionalWeakTable<ThreadState,EditorPane> editors=new();
    Func<bool,string?>? editorPicker=null;
    Func<string,bool>? editorConfirm=null;
    static bool ConfirmDiscard(string description)=>MessageBox.Show(description,
        "Maple editor",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes;
    internal static bool CanQuitEditor(IEnumerable<ThreadState> threads)=>
        !threads.Any(t=>documents.TryGetValue(t,out var d)&&d.Dirty)||
        ConfirmDiscard("Quit Maple and discard unsaved editor changes? Choose No to return and save them.");
    bool CanDiscardEditor()=>!documents.TryGetValue(Thread,out var d)||!d.Dirty||
        (editorConfirm??ConfirmDiscard)("Discard unsaved edits to "+d.Name+"?");
    string EditorSelectionOrText(){
        if(!documents.TryGetValue(Thread,out var d))return "";
        return d.Length>0?d.Text.Substring(d.Start,d.Length):d.Text;
    }
    Func<MapleDesk,string,bool>? CaptureEditorEdit(){
        var thread=Thread;
        if(!documents.TryGetValue(thread,out var d)||d.Text.Length==0)return null;
        int version=d.Revision,start=d.Length>0?d.Start:0,length=d.Length>0?d.Length:d.Text.Length;
        // A conversation outlives its panel. Never retain a closed window or
        // apply the replacement to a hidden, obsolete text box.
        return (panel,replacement)=>{
            if(!ReferenceEquals(panel.Thread,thread)||version!=d.Revision||replacement.Contains('\0'))return false;
            var pane=panel.editors.GetValue(thread,_=>new EditorPane(panel,d));
            try{pane.Change(start,length,replacement);return true;}
            catch(PanelError){return false;}
        };
    }
    void OpenEditor()=>RunEditorCommand("editor","");
    void RunEditorCommand(string name,string argument){
        if(running!=null||dialog)return;
        var doc=documents.GetValue(Thread,_=>new EditorBuffer());
        var pane=editors.GetValue(Thread,_=>new EditorPane(this,doc));
        if(!content.Children.Contains(pane.View))ContentView(pane.View,true);
        pane.Run(name,argument);
    }

    sealed class EditorPane
    {
        readonly MapleDesk desk;
        readonly EditorBuffer doc;
        internal readonly DockPanel View=new();
        internal readonly TextBox Body;
        readonly TextBlock title,position;
        internal readonly TextBlock Notice;
        readonly Border prompt=new();
        const string NL="\r\n";
        bool restoring;

        internal EditorPane(MapleDesk owner,EditorBuffer document){
            desk=owner;doc=document;
            var paint=owner.p;
            title=Text("",paint.Text,13,true);
            position=Text("",paint.Soft,11);
            Notice=Copy("",paint.Soft,12);
            var toolbar=Line(
                WithIcon(new ChatIcon(Lucide.FileBraces,paint.Accent),title),
                IconButton(paint,Lucide.FolderOpen,"Open document",()=>Run("open")),
                IconButton(paint,Lucide.Save,"Save document",()=>Run("save")),
                IconButton(paint,Lucide.Search,"Find in document",()=>Run("find")),
                IconButton(paint,Lucide.Paperclip,"Preview editor text",()=>Run("share")));
            toolbar.Margin=new Thickness(0,7,0,5);
            var top=Group(toolbar,prompt);
            DockPanel.SetDock(top,Dock.Top);View.Children.Add(top);
            var footer=Group(Notice,Line(position,Tap(paint,"Commands",()=>owner.OpenSlashPalette(),false,"Editor commands · Ctrl+/"),
                Tap(paint,"Chat",owner.Home,icon:Lucide.ArrowLeft)));
            footer.Margin=new Thickness(0,5,0,0);
            DockPanel.SetDock(footer,Dock.Bottom);View.Children.Add(footer);

            Body=Field(paint,"Editor document",true,2*1024*1024);
            Body.FontFamily=Paint.Mono;Body.FontSize=13;Body.AcceptsTab=true;
            Body.IsInactiveSelectionHighlightEnabled=true;
            Body.IsUndoEnabled=false;Body.Text=doc.Text;
            SetWrap(doc.Wrap);
            Body.Select(doc.Start,doc.Length);
            Body.TextChanged+=(_,_)=>{
                if(!restoring){doc.Push(doc.Undo);doc.Redo.Clear();}
                doc.Revision++;doc.Text=Body.Text;Notice.Text="";Update();
            };
            Body.SelectionChanged+=(_,_)=>Update();
            Body.PreviewKeyDown+=(_,e)=>{
                string? name=(Keyboard.Modifiers,e.Key) switch{
                    (ModifierKeys.Control,Key.O)=>"open",(ModifierKeys.Control,Key.S)=>"save",
                    (ModifierKeys.Control|ModifierKeys.Shift,Key.S)=>"saveas",
                    (ModifierKeys.Control,Key.N)=>"blank",(ModifierKeys.Control,Key.F)=>"find",
                    (ModifierKeys.Control,Key.H)=>"replace",(ModifierKeys.Control,Key.G)=>"goto",
                    (ModifierKeys.Control,Key.Z)=>"undo",(ModifierKeys.Control,Key.Y)=>"redo",
                    (ModifierKeys.Control|ModifierKeys.Shift,Key.Z)=>"redo",
                    (ModifierKeys.None,Key.F3)=>"findnext",(ModifierKeys.Shift,Key.F3)=>"findprev",
                    (ModifierKeys.Shift,Key.Tab)=>"outdent",
                    (ModifierKeys.None,Key.Tab) when Body.SelectionLength>0=>"indent",_=>null
                };
                if(name!=null){e.Handled=true;Run(name);}
            };
            View.Children.Add(Input(paint,Body));Update();
        }

        void SetWrap(bool wrap){
            doc.Wrap=wrap;
            Body.TextWrapping=wrap?TextWrapping.Wrap:TextWrapping.NoWrap;
            Body.HorizontalScrollBarVisibility=wrap?ScrollBarVisibility.Disabled:ScrollBarVisibility.Auto;
        }
        void Update(){
            doc.Start=Body.SelectionStart;doc.Length=Body.SelectionLength;
            title.Text=(doc.Dirty?"● ":"")+doc.Name;
            title.ToolTip=doc.FileName.Length>0?doc.FileName:"Local editor";
            var prefix=Body.Text.AsSpan(0,Body.CaretIndex);
            position.Text=$"Ln {prefix.Count('\n')+1}  Col {prefix.Length-prefix.LastIndexOf('\n')}";
            position.ToolTip=$"{Body.Text.Length:N0} characters · {doc.Length:N0} selected · {doc.Encoding.WebName}";
        }
        void Prompt(string name,string hint){
            var field=Field(desk.p,hint,false,5000);
            var label=Caption(desk.p,hint);
            void Apply(){if(field.Text.Length>0)Run(name,field.Text);}
            field.PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Enter){e.Handled=true;Apply();}};
            var entry=Input(desk.p,field);
            entry.Margin=new Thickness(0,0,6,0);
            var row=Line(entry,Tap(desk.p,"Apply",Apply,true),
                IconButton(desk.p,Lucide.X,"Close editor prompt",()=>{prompt.Child=null;Body.Focus();}));
            row.Margin=new Thickness(0,0,0,7);
            prompt.Child=Group(label,row);
            if(name=="find")field.Text=Body.SelectedText.Length is >0 and <=5000?Body.SelectedText:doc.Query;
            field.SelectAll();field.Focus();
        }
        string? Pick(bool save){
            if(desk.editorPicker!=null)return desk.editorPicker(save);
            FileDialog dlg=save?new SaveFileDialog{Title="Save editor document",FileName=doc.Name,DefaultExt=".txt",OverwritePrompt=true}
                :new OpenFileDialog{Title="Open in Maple editor"};
            dlg.Filter="All files|*.*|Text|*.txt|Markdown|*.md|JSON|*.json";
            desk.dialog=true;
            try{return dlg.ShowDialog(desk)==true?dlg.FileName:null;}
            finally{desk.dialog=false;}
        }
        void Load(EditorBuffer replacement){
            doc.Revision++;
            doc.Saved=replacement.Saved;doc.FileName=replacement.FileName;doc.Eol=replacement.Eol;
            doc.Encoding=replacement.Encoding;doc.Original=replacement.Original;doc.Query="";
            doc.Undo.Clear();doc.Redo.Clear();
            Restore(new(replacement.Text,0,0));
            Body.Select(0,0);Body.ScrollToHome();Update();
        }
        void Restore(EditorBuffer.Snapshot snapshot){
            restoring=true;
            try{
                Body.Text=snapshot.Text;
                Body.Select(snapshot.Start,snapshot.Length);
            }finally{restoring=false;}
        }
        void History(bool undo){
            var source=undo?doc.Undo:doc.Redo;
            if(source.Count==0){Notice.Text=undo?"Nothing to undo.":"Nothing to redo.";return;}
            doc.Push(undo?doc.Redo:doc.Undo);
            var previous=source[^1];source.RemoveAt(source.Count-1);
            Restore(previous);
        }
        internal void Change(int start,int length,string replacement){
            replacement=replacement.ReplaceLineEndings(NL);
            if(Body.Text.Length-length+replacement.Length>Body.MaxLength)throw new PanelError("Edit exceeds the document size limit.");
            Body.Select(start,length);
            Body.SelectedText=replacement;
            Body.Select(start,replacement.Length);
        }
        void Rows(string command,string argument){
            string text=Body.Text;
            bool batch=command is "sort" or "sortdesc" or "unique" or "trim" or "unblank" or "join";
            int start=doc.Start,end=start+doc.Length;
            if(batch&&doc.Length==0){
                // Preserve the document terminator outside a whole-file sort.
                // A selected blank line still belongs to a selected range.
                start=0;end=text.EndsWith(NL,StringComparison.Ordinal)?text.Length-NL.Length:text.Length;
            }
            else{
                start=text.AsSpan(0,start).LastIndexOf('\n')+1;
                if(end>start&&text[end-1]=='\n')end-=2;
                int next=text.IndexOf(NL,end,StringComparison.Ordinal);
                end=next<0?text.Length:next;
            }
            string block=text[start..end];
            switch(command){
                case "selectline":Body.Select(start,block.Length);return;
                case "duplicate":
                    if(doc.Length==0)Change(end,0,NL+block);
                    else Change(doc.Start+doc.Length,0,Body.SelectedText);
                    return;
                case "deleteline":
                    if(end<text.Length)end+=2;
                    else if(start>=2)start-=2;
                    Change(start,end-start,"");return;
                case "moveup":
                    if(start==0)return;
                    int above=text.AsSpan(0,start-2).LastIndexOf('\n')+1;
                    Change(above,end-above,block+NL+text[above..(start-2)]);
                    Body.Select(above,block.Length);return;
                case "movedown":
                    if(end==text.Length)return;
                    int below=text.IndexOf(NL,end+2,StringComparison.Ordinal);
                    if(below<0)below=text.Length;
                    Change(start,below-start,text[(end+2)..below]+NL+block);
                    Body.Select(below-block.Length,block.Length);return;
            }
            string prefix=argument.Length>0?argument:Path.GetExtension(doc.Name).ToLowerInvariant() switch{
                ".py" or ".ps1" or ".sh" or ".yaml" or ".yml" or ".rb"=>"#",
                ".sql" or ".lua"=>"--",_=>"//"
            };
            if(prefix.Length>32)throw new PanelError("Use a separator or comment prefix of 32 characters or less.");
            string Uncomment(string line){
                int indent=line.Length-line.TrimStart().Length;
                if(!line.AsSpan(indent).StartsWith(prefix,StringComparison.Ordinal))return line;
                int count=prefix.Length;
                if(line.AsSpan(indent+count).StartsWith(" "))count++;
                return line.Remove(indent,count);
            }
            string[] lines=block.Split(NL);
            if(command=="comment"&&(long)lines.Length*(prefix.Length+1)+text.Length>Body.MaxLength)
                throw new PanelError("Commenting all those lines would exceed the document size limit.");
            IEnumerable<string> result=command switch{
                "indent"=>lines.Select(x=>"    "+x),
                "outdent"=>lines.Select(x=>x.StartsWith('\t')?x[1..]:x[Math.Min(4,x.Length-x.TrimStart(' ').Length)..]),
                "comment"=>lines.Select(x=>x.Insert(x.Length-x.TrimStart().Length,prefix+" ")),
                "uncomment"=>lines.Select(Uncomment),
                "sort"=>lines.Order(StringComparer.OrdinalIgnoreCase),
                "sortdesc"=>lines.OrderDescending(StringComparer.OrdinalIgnoreCase),
                "unique"=>lines.Distinct(StringComparer.Ordinal),
                "trim"=>lines.Select(x=>x.TrimEnd()),
                "unblank"=>lines.Where(x=>!string.IsNullOrWhiteSpace(x)),
                "join"=>lines.Select(x=>x.Trim()),
                _=>throw new PanelError("Unknown editor command.")
            };
            Change(start,block.Length,string.Join(command=="join"?argument.Length==0?" ":argument:NL,result));
        }
        void Find(string query,bool previous=false){
            if(query==""){Prompt("find","Find exact text");return;}
            doc.Query=query;
            int start=doc.Start;
            var text=Body.Text;
            int index=previous?text.AsSpan(0,start).LastIndexOf(query,StringComparison.Ordinal)
                :text.IndexOf(query,start+doc.Length,StringComparison.Ordinal);
            if(index<0)index=previous?text.LastIndexOf(query,StringComparison.Ordinal):text.IndexOf(query,StringComparison.Ordinal);
            if(index<0)throw new PanelError("No exact match.");
            Body.Select(index,query.Length);
        }
        void Replace(string argument,bool all){
            int split=argument.IndexOf("=>",StringComparison.Ordinal);
            if(split<=0){Prompt(all?"replaceall":"replace","Find => replacement");return;}
            string query=argument[..split].TrimEnd(),replacement=argument[(split+2)..].TrimStart();
            if(query.Length==0)throw new PanelError("Enter text to find before =>.");
            if(!all){
                if(Body.SelectedText!=query)Find(query);
                doc.Query=query;Change(doc.Start,doc.Length,replacement);
                Body.Select(doc.Start+doc.Length,0);return;
            }
            int count=Body.Text.AsSpan().Count(query.AsSpan());
            if(count==0)throw new PanelError("No exact match.");
            if((long)count*(replacement.Length-query.Length)+Body.Text.Length>Body.MaxLength)
                throw new PanelError("Replacement would exceed the document size limit.");
            doc.Query=query;
            Change(0,Body.Text.Length,Body.Text.Replace(query,replacement,StringComparison.Ordinal));
            Notice.Text=$"Replaced {count:N0} matches.";
        }
        internal void Run(string name,string arg=""){
            prompt.Child=null;
            Notice.Text="";Notice.Foreground=desk.p.Soft;
            Body.Focus();
            try{
                switch(name){
                    case "editor":return;
                    case "blank":
                        if(desk.CanDiscardEditor())Load(new());
                        return;
                    case "open":
                        if(Pick(false) is string file&&desk.CanDiscardEditor())Load(EditorBuffer.Read(file));
                        return;
                    case "save":case "saveas":
                        string? path=name=="save"&&doc.FileName!=""?doc.FileName:Pick(true);
                        if(path==null)return;
                        doc.Save(path);Update();Notice.Text="Saved locally.";return;
                    case "revert":
                        if(desk.CanDiscardEditor())Load(doc.FileName==""?new():EditorBuffer.Read(doc.FileName));
                        return;
                    case "undo":case "redo":History(name=="undo");break;
                    case "wrap":SetWrap(!doc.Wrap);Notice.Text=doc.Wrap?"Word wrap on":"Word wrap off";return;
                    case "find":Find(arg);break;
                    case "findnext":case "findprev":Find(doc.Query,name=="findprev");break;
                    case "replace":case "replaceall":Replace(arg,name=="replaceall");break;
                    case "goto":
                        if(arg==""){Prompt(name,"Go to line number");return;}
                        if(!int.TryParse(arg,out int line)||line<1)throw new PanelError("Enter a positive line number.");
                        int at=0;
                        for(int i=1;i<line;i++){
                            at=Body.Text.IndexOf('\n',at)+1;
                            if(at==0)throw new PanelError("This line is past the end of the document.");
                        }
                        Body.Select(at,0);break;
                    case "share":
                        string share=desk.EditorSelectionOrText();
                        if(share.Length==0)throw new PanelError("Select or enter some text to share.");
                        if(share.Length>9000)throw new PanelError("Select up to 9,000 characters to preview.");
                        if(desk.Thread.Attachment!="")throw new PanelError("Remove the current chat attachment before sharing.");
                        desk.Preview("Editor "+(doc.Length==0?"document":"selection"),share,null);return;
                    case "selectall":Body.SelectAll();return;
                    case "insert":case "append":
                        if(arg==""){Prompt(name,name=="insert"?"Text to insert":"Text to append");return;}
                        if(name=="append")Change(Body.Text.Length,0,arg);
                        else Change(doc.Start,doc.Length,arg);
                        Body.Select(doc.Start+doc.Length,0);break;
                    case "uppercase":case "lowercase":case "titlecase":case "stats":
                    case "json":case "minify":case "split":
                        string source=desk.EditorSelectionOrText();
                        if(name=="stats"){
                            int words=0;bool word=false;
                            foreach(var ch in source){
                                if(char.IsWhiteSpace(ch))word=false;
                                else if(!word){words++;word=true;}
                            }
                            Notice.Text=(doc.Length==0?"Document":"Selection")+
                                $" · {source.AsSpan().Count('\n')+1:N0} lines · {words:N0} words · {source.Length:N0} characters";
                            return;
                        }
                        string transformed=name switch{
                            "uppercase"=>source.ToUpperInvariant(),
                            "lowercase"=>source.ToLowerInvariant(),
                            "titlecase"=>CultureInfo.InvariantCulture.TextInfo.ToTitleCase(source.ToLowerInvariant()),
                            "split"=>source.Replace(arg.Length==0?",":arg,NL,StringComparison.Ordinal),
                            _=>JsonSerializer.Serialize(JsonElement.Parse(source,new JsonDocumentOptions{
                                AllowDuplicateProperties=false}),new JsonSerializerOptions{WriteIndented=name=="json"})
                        };
                        Change(doc.Length==0?0:doc.Start,source.Length,transformed);break;
                    default:Rows(name,arg);break;
                }
                if(prompt.Child==null&&Body.IsLoaded){
                    int index=Body.GetLineIndexFromCharacterIndex(Body.SelectionStart);
                    if(index>=0)Body.ScrollToLine(index);
                }
            }catch(Exception e)when(e is JsonException or IOException or UnauthorizedAccessException or ArgumentException or PanelError){
                Notice.Text=e switch{
                    PanelError=>e.Message,JsonException=>"Invalid JSON. Check the selection and duplicate keys.",
                    DecoderFallbackException=>"Choose UTF-8 text or a Unicode file with a byte order mark.",
                    _=>"Could not complete the edit. Check the file and permissions."
                };
                Notice.Foreground=desk.p.Plot[1];
            }
        }
    }
}
