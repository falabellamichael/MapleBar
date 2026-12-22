using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MapleBar;

internal sealed class Transcript
{
    static readonly JsonSerializerOptions json=new(){
        WriteIndented=true,DefaultIgnoreCondition=JsonIgnoreCondition.WhenWritingNull,
        PropertyNamingPolicy=JsonNamingPolicy.CamelCase
    };
    public static string Json(object value)=>JsonSerializer.Serialize(value,json);
    public static string Plural(int n,string word)=>$"{n:N0} {word}"+(n==1?"":"s");
    public const string EstimateNote="~ marks an estimate. Maple uses provider estimates when available, otherwise about 4 characters per token. Input includes Maple’s instructions. Hidden tokens and provider overhead may be missing.";
    public const string SpeedNote="Output speed excludes prompt processing and the wait for first text. Maple uses server generation speed when available, otherwise it estimates visible text after the first batch. ~ marks estimates. Short bursts without server timing show a dash and do not count toward average speed.";
    public const string CopyNote="Copies include sent messages, replies, timing and action history. Drafts, local tool arguments and unattached results stay out.";
    public int Messages {get;}
    public int Tools {get;}
    public int Requests {get;}
    public int Failed {get;}
    public string Input {get;}
    public string Output {get;}
    public string Tokens {get;}
    public string Speed {get;}
    public int TimedReplies {get;}
    public string Duration {get;}
    public int Estimated {get;}
    public int Unmetered {get;}
    public int Reported {get;}
    public Transcript(IEnumerable<Turn> turns)
    {
        var entries=turns.ToArray();
        Tools=entries.Count(x=>x.Tool!=null);
        Messages=entries.Length-Tools;
        var calls=entries.Select(t=>t.Reply).OfType<ReplyInfo>().ToList();
        Requests=calls.Count;
        Failed=calls.Count(r=>r.Outcome is "Failed" or "Stopped");
        var used=calls.Where(r=>r.Characters>0||r.Total!=null||r.Output!=null||r.Input!=null).ToList();
        Unmetered=Requests-used.Count;
        Reported=used.Count(r=>!r.ApproximateTotal);
        Estimated=used.Count-Reported;
        Input=ReplyInfo.Count(used.Sum(r=>r.InputCount),used.Any(r=>r.Input==null));
        long output=used.Sum(r=>r.OutputCount);
        bool estimated=used.Any(r=>r.Output==null);
        Output=ReplyInfo.Count(output,estimated);
        Tokens=ReplyInfo.Count(used.Sum(r=>r.TotalCount),Estimated>0);
        var samples=used.Select(r=>r.Sample).OfType<ReplyInfo.OutputSample>().ToArray();
        TimedReplies=samples.Length;
        Speed=TimedReplies==0?"—":new ReplyInfo.OutputSample(samples.Sum(s=>s.Tokens),
            samples.Sum(s=>s.Ms),samples.Any(s=>s.Estimated)).Display;
        Duration=ReplyInfo.DurationText(calls.Sum(r=>r.ElapsedMs));
    }
    public static string Export(Provider provider,ThreadState thread,bool asJson)
    {
        var turns=thread.Messages.Where(t=>!t.LocalOnly).ToList();
        var totals=new Transcript(turns);
        if(asJson)return Json(new{
            provider=provider.ToString(),totals,measurement=SpeedNote,estimates=EstimateNote,
            turns=turns.Select(t=>new {t.At,t.role,text=t.Tool==null?t.content:null,t.Reply,t.Tool})
        });
        var text=new StringBuilder();
        text.AppendLine($"Maple AI · {provider}  |  {Plural(totals.Messages,"message")} · {Plural(totals.Tools,"tool")}")
            .AppendLine($"{totals.Tokens} tokens · {totals.Input} in · {totals.Output} out · {totals.Speed} · {totals.Duration}");
        if(totals.Estimated>0)text.AppendLine(EstimateNote);
        foreach(var turn in turns){
            text.AppendLine().Append($"[{turn.At:yyyy-MM-dd HH:mm:ss zzz}] ");
            if(turn.Tool is ToolTrace tool){
                text.AppendLine($"Tool · {tool.Name} · {tool.Origin} · {tool.Status}"+(tool.AutoApproved?" · YOLO":""));
                if(tool.ElapsedMs is double ms)text.AppendLine($"{ReplyInfo.DurationText(ms)} · {tool.Characters:N0} characters · {tool.PreviewState}");
                if(tool.Problem!=null)text.AppendLine(tool.Problem);
                continue;
            }
            text.AppendLine(turn.role=="user"?"You":turn.role=="local"?"Maple · local":provider.ToString()).AppendLine(turn.content);
            if(turn.Reply is ReplyInfo r){
                string visible=r.SecondaryTextSpeed is string v?" · visible "+v:"";
                string speed=r.TokensPerSecond==null?"Speed unavailable":r.SpeedSource+" "+r.Speed;
                text.AppendLine($"[{r.Model??r.Requested} · {r.Outcome} · {r.TokenPair} · {speed} · {r.Delivery}{visible} · {r.Duration}]");
                if(r.Problem!=null)text.AppendLine(r.Problem);
            }
        }
        return text.ToString().TrimEnd();
    }
}
