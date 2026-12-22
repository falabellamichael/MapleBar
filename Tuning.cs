using System.Text.RegularExpressions;

namespace MapleBar;

internal static class Tuning
{
    internal sealed record Setting(string Key,string Title,string Prefix,string Unit,string Choices="",bool Memory=false);
    internal static readonly Setting[] Settings=[
        new("min","Minimum core","Minimum setting","MHz"),
        new("max","Maximum core","Maximum setting","MHz"),
        new("voltage","Core voltage","Voltage setting","mV"),
        new("power","Power limit","Power limit","%"),
        new("preset","Radeon preset","Preset","", "quiet balanced"),
        new("auto","Automatic tuning","Auto tuning","","undervolt gpu vram"),
        new("reset","Reset all Radeon tuning","Factory tuning","","factory"),
        new("vram","Maximum VRAM clock","Maximum VRAM","MHz",Memory:true),
        new("timing","VRAM timing","VRAM timing","","default fast",true),
        new("zero","Zero RPM","Zero RPM","","on off",true),
        new("fan","Fan curve","Fan curve","",Memory:true)
    ];
    internal static bool IsSetting(string action){
        int index=action.IndexOf('_');
        return index>0 && action[..index] is "set" or "check" && Settings.Any(x=>x.Key==action[(index+1)..]);
    }
    internal static string Value(Proposal call){
        string value=call.Field("value");
        string kind=call.Field("action").Split('_').Last();
        if(kind is "min" or "max" or "vram"&&call.Field("mhz") is {Length:>0} mhz){
            if(value!=""&&value!=mhz)throw new PanelError("Conflicting frequency values.");
            return mhz;
        }
        return value.Trim().ToLowerInvariant();
    }
    internal static Proposal Command(string key,string value,bool write){
        string field=key is "min" or "max" or "vram"?"mhz":"value";
        return new("pc_gpu",new(){["action"]=(write?"set_":"check_")+key,[field]=value.Trim().TrimStart('+').ToLowerInvariant()});
    }
    // Resolve the short provider form before YOLO, review and duplicate checks.
    // A request scoped to one component must never become a whole-card reset.
    internal static Proposal NormalizeReset(Proposal call){
        if(call.Name!="pc_gpu")return call;
        string action=call.Field("action");
        if(action is not ("reset" or "set_reset" or "check_reset"))return call;
        if(call.Args.Any(p=>p.Key is not ("action" or "value"))||
            (call.Args.ContainsKey("value")&&Value(call)!="factory"))
            throw new PanelError("A factory reset changes all Radeon tuning. Use a specific setting to change just one value.");
        return Command("reset","factory",action!="check_reset");
    }
    internal static bool Requested(string? text,Proposal proposal){
        if(string.IsNullOrWhiteSpace(text))return false;
        var expected=DirectCommand.Parse(text);
        return expected?.Name=="pc_gpu"&&expected.Field("action")==proposal.Field("action")&&Value(expected)==Value(proposal);
    }
    internal static Proposal? Parse(string s){
        if(Regex.IsMatch(s,@"\A(?:reset|restore) (?:(?:my |the )?all |my |the )?(?:amd )?(?:gpu|radeon(?: gpu)?) (?:(?:tuning|settings)(?: to (?:factory )?defaults?)?|to (?:factory )?defaults?)(?: now)?\z",
            RegexOptions.IgnoreCase|RegexOptions.CultureInvariant|RegexOptions.NonBacktracking))
            return Command("reset","factory",true);
        if(s.Equals("check GPU reset",StringComparison.OrdinalIgnoreCase))return Command("reset","factory",false);
        if(s.StartsWith("/gpu ",StringComparison.OrdinalIgnoreCase)){
            var parts=s.ToLowerInvariant().Split(' ',4,StringSplitOptions.RemoveEmptyEntries);
            if(parts is [_, "reset"] or [_, "reset", "factory"])return Command("reset","factory",true);
            if(parts is [_, "check", "reset"])return Command("reset","factory",false);
            if(parts.Length==4&&parts[1] is "set" or "check"&&Settings.Any(x=>x.Key==parts[2]))
                return Command(parts[2],parts[3],parts[1]=="set");
            if(parts.Length==2&&parts[1]=="status")return new("pc_gpu",new(){["action"]="status"});
            throw new PanelError("Use /gpu status or /gpu check followed by a setting and value.");
        }
        var m=Regex.Match(s,@"\A(check|set|change) (?:my |the )?(?:gpu |radeon )?(vram(?: clock| frequency)?|vram timings?|gpu voltage|core voltage|gpu power limit|power limit|zero rpm|fan curve|gpu preset|preset|auto tuning)(?: to)? ([a-z0-9:+,\-]+)\s*(mhz|mv|%)?\z",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant|RegexOptions.NonBacktracking);
        if(!m.Success)return null;
        string label=m.Groups[2].Value.ToLowerInvariant();
        string key=label switch{
            "vram timing" or "vram timings"=>"timing","vram" or "vram clock" or "vram frequency"=>"vram",
            "core voltage" or "gpu voltage"=>"voltage","power limit" or "gpu power limit"=>"power",
            "zero rpm"=>"zero","fan curve"=>"fan","preset" or "gpu preset"=>"preset",_=>"auto"
        };
        if(!s.Contains("gpu",StringComparison.OrdinalIgnoreCase)&&!s.Contains("radeon",StringComparison.OrdinalIgnoreCase)&&
           !s.Contains("vram",StringComparison.OrdinalIgnoreCase))return null;
        string unit=m.Groups[4].Value.ToLowerInvariant(),value=m.Groups[3].Value.ToLowerInvariant();
        if(unit==""&&key is "vram" or "voltage"){
            unit=key=="vram"?"mhz":"mv";
            if(!value.EndsWith(unit))return null;
            value=value[..^unit.Length];
        }
        if(unit!=Settings.Single(x=>x.Key==key).Unit.ToLowerInvariant())return null;
        return Command(key,value,!m.Groups[1].Value.Equals("check",StringComparison.OrdinalIgnoreCase));
    }
}
