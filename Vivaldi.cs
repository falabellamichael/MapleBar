using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace MapleBar;

internal enum Page { Notes, Tasks, Events }
internal sealed record Entry(string Title,string Body,DateTime? Start=null,DateTime? End=null,
    bool AllDay=false,bool Done=false,string Place="",Guid? LocalId=null)
{
    // Vivaldi stores an exclusive end for multi-day events.
    internal bool On(DateTime date)=>Start is DateTime s && s.Date<=date &&
        (s.Date==date||End>date);
    internal bool Upcoming(DateTime now)=>Start>=now || End>now || (AllDay&&Start?.Date==now.Date);
}
internal sealed record Snapshot(List<Entry> Items,string? Error=null);

internal static class Vivaldi
{
    static readonly string home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Vivaldi");
    internal static readonly string Profile=Path.Combine(home,"User Data","Default");

    public static void Open(Page page)=>OpenSection(page==Page.Notes?"vivaldi://notes/":"vivaldi://calendar/");
    public static void Wake()=>OpenSection("chrome-extension://cimoohehieeoabocnihoplboagcejpnj/maple-connect.html");
    static void OpenSection(string url)
    {
        string[] paths=[home,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Vivaldi")];
        foreach(string folder in paths){
            var exe=Path.Combine(folder,"Application","vivaldi.exe");
            if(!File.Exists(exe))continue;
            try{
                var launch=new ProcessStartInfo(exe){UseShellExecute=false};
                launch.ArgumentList.Add("--profile-directory=Default");
                launch.ArgumentList.Add(url);
                using var process=Process.Start(launch);
                return;
            }catch(System.ComponentModel.Win32Exception){break;}
        }
        System.Windows.MessageBox.Show("Open Vivaldi from Start to view or edit this item.","Maple Bar");
    }
    internal static Snapshot Read(Page page,DateTime month,string? profile=null)
    {
        try{
            string file=Path.Combine(profile??Profile,page==Page.Notes?"Notes":"Calendar");
            if(!File.Exists(file))return new([],"No local Vivaldi data found");
            return new(page==Page.Notes?Notes(file):Calendar(file,page==Page.Tasks,month));
        }catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or InvalidDataException or
            JsonException or InvalidOperationException or DllNotFoundException or EntryPointNotFoundException){
            // Never log the original exception, which could include a note or calendar field.
            return new([],"Vivaldi data unavailable. Try refreshing.");
        }
    }

    internal static DateTime? Stamp(long raw,bool floating)
    {
        if(raw<=0||raw>265046774399999999)return null;
        var utc=DateTime.FromFileTimeUtc(raw*10);
        return floating?DateTime.SpecifyKind(utc,DateTimeKind.Unspecified):utc.ToLocalTime();
    }
    static string Clip(string value,int limit)=>value.Length<=limit?value:value[..limit]+"…";
    static List<Entry> Notes(string file)
    {
        using var src=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
        if(src.Length>32*1024*1024)throw new InvalidDataException();
        using var doc=JsonDocument.Parse(src);
        var notes=new List<Entry>();
        static string Str(JsonElement item,string name)=>item.TryGetProperty(name,out var val)&&val.ValueKind==JsonValueKind.String
            ?val.GetString()??"":"";
        void Visit(JsonElement item)
        {
            var type=Str(item,"type");
            if(type=="trash")return;
            if(type=="note"){
                var content=Str(item,"content").Trim();
                string title=Str(item,"subject").Trim();
                if(title.Length==0){
                    int split=content.IndexOfAny(['\r','\n']);
                    title=split<0?content:content[..split];
                }
                if(title.Length==0)title="Untitled note";
                if(!long.TryParse(Str(item,"last_modified"),out long raw))long.TryParse(Str(item,"date_added"),out raw);
                notes.Add(new(Clip(title,250),Clip(content,8192),Stamp(raw,false)));
            }else if(item.TryGetProperty("children",out var children)&&children.ValueKind==JsonValueKind.Array){
                foreach(var child in children.EnumerateArray())Visit(child);
            }
        }
        Visit(doc.RootElement);
        notes.Sort((a,b)=>Nullable.Compare(b.Start,a.Start));
        return notes;
    }
    const string Sqlite="winsqlite3.dll";
    const CallingConvention C=CallingConvention.Cdecl;
    [DllImport(Sqlite,CallingConvention=C)] static extern int sqlite3_open_v2([MarshalAs(UnmanagedType.LPUTF8Str)] string path,out nint db,int flags,nint vfs);
    [DllImport(Sqlite,CallingConvention=C)] static extern int sqlite3_busy_timeout(nint db,int ms);
    [DllImport(Sqlite,CallingConvention=C)] static extern int sqlite3_prepare_v2(nint db,[MarshalAs(UnmanagedType.LPUTF8Str)]string sql,int length,out nint stmt,nint tail);
    [DllImport(Sqlite,CallingConvention=C)] static extern int sqlite3_bind_int64(nint stmt,int index,long value);
    [DllImport(Sqlite,CallingConvention=C)] static extern int sqlite3_step(nint stmt);
    [DllImport(Sqlite,CallingConvention=C)] static extern nint sqlite3_column_text(nint stmt,int col);
    [DllImport(Sqlite,CallingConvention=C)] static extern long sqlite3_column_int64(nint stmt,int col);
    [DllImport(Sqlite,CallingConvention=C)] static extern int sqlite3_finalize(nint stmt);
    [DllImport(Sqlite,CallingConvention=C)] static extern int sqlite3_close(nint db);

    static List<Entry> Calendar(string file,bool tasks,DateTime month)
    {
        const string select="""
            SELECT substr(e.title,1,250), substr(e.description,1,8192), e.start, e.end,
                   e.all_day, e.timezone, e.complete, e.due, substr(e.location,1,350)
            FROM events e JOIN calendar c ON c.id=e.calendar_id
            WHERE coalesce(e.trash,0)=0 AND coalesce(e.delete_pending,0)=0
              AND coalesce(e.is_template,0)=0 AND c.active<>0 AND coalesce(c.hidden,0)=0
              AND upper(coalesce(e.status,'')) NOT IN ('CANCELLED','CANCELED')
            """;
        const string upcoming=" AND e.task=0 AND (e.start>=?1 OR e.end>?1) AND e.start<?2 ORDER BY e.start, e.id";
        const string todo=" AND e.task=1 ORDER BY e.complete, e.last_modified DESC, e.id";
        nint db=0,stmt=0;
        static void Check(int result){if(result!=0)throw new InvalidDataException();}
        try{
            Check(sqlite3_open_v2(file,out db,1,0)); // SQLITE_OPEN_READONLY. Never create or repair a profile.
            Check(sqlite3_busy_timeout(db,200));
            Check(sqlite3_prepare_v2(db,select+(tasks?todo:upcoming),-1,out stmt,0));
            if(!tasks){
                // A full month grid, including spillover, plus the next six weeks of the agenda.
                // Pad for both floating and UTC time zones. Exact day filtering is done in local time.
                var first=new DateTime(month.Year,month.Month,1,0,0,0,DateTimeKind.Utc);
                Check(sqlite3_bind_int64(stmt,1,first.AddDays(-8).ToFileTimeUtc()/10));
                Check(sqlite3_bind_int64(stmt,2,first.AddDays(76).ToFileTimeUtc()/10));
            }
            string Text(int i)=>Marshal.PtrToStringUTF8(sqlite3_column_text(stmt,i))?.Trim()??"";
            long Number(int i)=>sqlite3_column_int64(stmt,i);
            List<Entry> records=[];
            int result;
            while((result=sqlite3_step(stmt))==100){ // SQLITE_ROW
                bool all=Number(4)!=0;
                bool floating=all||Text(5)=="X-VIVALDI-FLOATING";
                var start=Stamp(Number(2),floating);
                var end=Stamp(Number(3),floating);
                if(tasks){
                    start=Stamp(Number(7),floating)??end??start;
                    if(start?.Year<=1970)start=null;
                    end=null;
                }else if(start==null)continue;
                string title=Text(0);
                if(title.Length==0)title=tasks?"Untitled task":"Untitled event";
                records.Add(new(title,Text(1),start,end,all,Number(6)!=0,Text(8)));
            }
            if(result!=101)throw new InvalidDataException(); // SQLITE_DONE
            return records;
        }finally{
            if(stmt!=0)sqlite3_finalize(stmt);
            if(db!=0)sqlite3_close(db);
        }
    }
}
