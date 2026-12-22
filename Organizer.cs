using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MapleBar;

// Maple owns only its encrypted notebook. The browser's profile stays read-only.
internal sealed class Notebook(string folder)
{
    readonly string file=Path.Combine(folder,"notebook.dpapi");
    readonly object guard=new();
    public List<Entry> Read()
    {
        lock(guard){
            if(!File.Exists(file))return [];
            var raw=ProtectedData.Unprotect(File.ReadAllBytes(file),null,DataProtectionScope.CurrentUser);
            try{return JsonSerializer.Deserialize<List<Entry>>(raw)??throw new InvalidDataException();}
            finally{CryptographicOperations.ZeroMemory(raw);}
        }
    }
    public Entry Save(string title,string text,Guid? id=null)
    {
        title=title.Trim();text=text.Trim();
        if(title==""&&text=="")throw new PanelError("Write a title or a note first.");
        if(text.Length>32000||title.Length>200)throw new PanelError("Use up to 200 title characters and 32,000 note characters.");
        if(title==""){
            var first=text.Split(['\r','\n'],2)[0];
            title=first[..Math.Min(90,first.Length)];
        }
        var item=new Entry(title,text,DateTime.Now,LocalId:id??Guid.NewGuid());
        lock(guard){
            var entries=Read();
            if(id!=null&&entries.RemoveAll(x=>x.LocalId==id)==0)throw new PanelError("This note was removed. Reopen Notes.");
            entries.Insert(0,item);
            var raw=JsonSerializer.SerializeToUtf8Bytes(entries);
            try{
                var temp=file+".new";
                File.WriteAllBytes(temp,ProtectedData.Protect(raw,null,DataProtectionScope.CurrentUser));
                File.Move(temp,file,true);
            }finally{CryptographicOperations.ZeroMemory(raw);}
        }
        return item;
    }
}
internal static class Organizer
{
    internal static readonly Notebook Notes=new(Program.State);
    // Keep successful writes visible while Vivaldi synchronizes its local copy.
    static readonly List<(Entry item,DateTime saved)> recent=[];
    internal static Snapshot Read(Page page,DateTime month)
    {
        var copy=Vivaldi.Read(page,month);
        if(page==Page.Notes){
            var own=Notes.Read();
            if(own.Count==0)return copy;
            own.AddRange(copy.Items);
            return new(own.OrderByDescending(n=>n.Start).ToList());
        }
        if(page!=Page.Events)return copy;
        lock(recent){
            recent.RemoveAll(x=>DateTime.UtcNow-x.saved>TimeSpan.FromMinutes(30)||
                copy.Items.Exists(e=>x.item.Title==e.Title&&x.item.Start==e.Start));
            if(recent.Count==0)return copy;
            return new(copy.Items.Concat(recent.Select(x=>x.item)).OrderBy(x=>x.Start).ToList());
        }
    }
    internal static JsonObject CalendarBody(Entry item,bool overlap)
    {
        if(string.IsNullOrWhiteSpace(item.Title)||item.Title.Length>200)throw new PanelError("Enter an event title of up to 200 characters.");
        if(item.Start is not DateTime from||item.End is not DateTime until||until<=from)
            throw new PanelError("Choose an end after the start.");
        string Time(DateTime time){
            if(item.AllDay)return time.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);
            time=DateTime.SpecifyKind(time,DateTimeKind.Unspecified);
            if(TimeZoneInfo.Local.IsInvalidTime(time)||TimeZoneInfo.Local.IsAmbiguousTime(time))
                throw new PanelError("That time falls in a clock change. Choose another time.");
            return new DateTimeOffset(time).ToString("yyyy-MM-dd'T'HH:mm:sszzz",CultureInfo.InvariantCulture);
        }
        return new JsonObject{
            ["calendar"]="primary",["title"]=item.Title.Trim(),["description"]=item.Body.Trim(),
            ["location"]=item.Place.Trim(),["start"]=Time(from),["end"]=Time(until),["allow_conflict"]=overlap
        };
    }
    internal static async Task AddEvent(Entry item,bool overlap,CancellationToken token,
        Func<string,JsonObject,CancellationToken,Task<string>>? transport=null)
    {
        var args=CalendarBody(item,overlap);
        var reply=await (transport??MapleLink.Call)("vivaldi_create_event",args,token);
        var result=JsonNode.Parse(reply);
        if(result?["success"]?.GetValue<bool>()!=true||result["created"]?.GetValue<bool>()!=true||
            string.IsNullOrEmpty(result["event"]?["event_id"]?.ToString()))
            throw new PanelError("Save unconfirmed. Check Google Calendar before retrying.");
        if(transport==null)lock(recent)recent.Add((item,DateTime.UtcNow));
    }
}
