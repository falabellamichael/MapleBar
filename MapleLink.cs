using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MapleBar;

internal enum Provider { REACH, Codex, Devin, Cohere }
internal sealed record Catalog(string[] Models,string? Issue=null,IReadOnlyDictionary<string,string>? Names=null)
{
    public string Label(string id)=>Names?.GetValueOrDefault(id)??id;
}
internal sealed class PanelError(string message):Exception(message);

internal static class MapleLink
{
    const string Bridge="http://127.0.0.1:47832";
    const string Cohere="https://api.cohere.com";
    static readonly string SharedCode=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Vivaldi-AI-Chat","bridge","server.js");
    static readonly string store=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"vivaldi-ai-panel","bridge-store.json");
    static readonly string auth=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".local","share","opencode","auth.json");
    static string KeyFile=>Path.Combine(Program.State,"cohere.dpapi");
    static readonly HttpClient local=new(new HttpClientHandler{UseProxy=false,AllowAutoRedirect=false,UseCookies=false}){Timeout=Timeout.InfiniteTimeSpan};
    static readonly HttpClient remote=new(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){Timeout=Timeout.InfiniteTimeSpan};
    static readonly SemaphoreSlim startup=new(1,1);
    static DateTime lastHealth;
    public static string Default(Provider p)=>p switch{
        Provider.REACH=>"deepseek-v4.1-flash", Provider.Codex=>"gpt-6.1-sol",
        Provider.Devin=>"swe-2-1", _=>"command-a-03-2025"
    };
    public static string Problem(Exception e)=>e switch{
        PanelError=>e.Message,OperationCanceledException=>"Request stopped or timed out.",
        HttpRequestException=>"Connection failed. Check the network and try again.",
        CryptographicException=>"Windows could not unlock the saved data for this account.",
        UnauthorizedAccessException=>"Access was denied. Choose a file you can access.",
        IOException=>"The file or connection is unavailable. Please retry.",
        _=>"Could not complete this request. Check the connection and try again."
    };
    static string Config(string file,params string[] keys){
        if(!File.Exists(file))return "";
        using var input=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
        using var doc=JsonDocument.Parse(input);
        var part=doc.RootElement;
        foreach(var key in keys)if(!part.TryGetProperty(key,out part))return "";
        return part.GetString()?.Trim()??"";
    }
    static string CohereKey(){
        if(File.Exists(KeyFile)){
            var bytes=ProtectedData.Unprotect(File.ReadAllBytes(KeyFile),null,DataProtectionScope.CurrentUser);
            try{return Encoding.UTF8.GetString(bytes);}
            finally{CryptographicOperations.ZeroMemory(bytes);}
        }
        return (Environment.GetEnvironmentVariable("COHERE_API_KEY")??Environment.GetEnvironmentVariable("CO_API_KEY")??"").Trim();
    }
    public static bool HasCohere=>File.Exists(KeyFile)||!string.IsNullOrEmpty(CohereKey());
    public static void ForgetCohere(){if(File.Exists(KeyFile))File.Delete(KeyFile);}
    public static async Task<Catalog> ConnectCohere(string secret,CancellationToken token)
    {
        secret=secret.Trim();
        if(secret.Length<8||secret.Any(char.IsWhiteSpace))throw new PanelError("Enter a valid Cohere API key.");
        Catalog cat=await Models(Provider.Cohere,token,secret);
        if(cat.Models.Length==0)throw new PanelError("No chat models are available for this key.");
        var raw=Encoding.UTF8.GetBytes(secret);
        try{
            var temp=KeyFile+".new";
            File.WriteAllBytes(temp,ProtectedData.Protect(raw,null,DataProtectionScope.CurrentUser));
            File.Move(temp,KeyFile,true);
        }finally{CryptographicOperations.ZeroMemory(raw);}
        return cat;
    }
    static async Task<bool> Healthy(CancellationToken cancel){
        using var limit=CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(1200);
        try{
            var health=await local.GetFromJsonAsync<JsonElement>(Bridge+"/health",limit.Token);
            return health.GetProperty("service").GetString()=="vivaldi-ai-panel-bridge"&&health.GetProperty("ok").GetBoolean();
        }catch(Exception e) when(e is HttpRequestException or OperationCanceledException or JsonException or KeyNotFoundException){return false;}
    }
    static async Task EnsureBridge(CancellationToken token)
    {
        await startup.WaitAsync(token);
        try{
            if(DateTime.UtcNow-lastHealth<TimeSpan.FromSeconds(20))return;
            if(!await Healthy(token)){
                token.ThrowIfCancellationRequested();
                if(!File.Exists(store)||!File.Exists(SharedCode))throw new PanelError("Connect the local Vivaldi AI Panel bridge first.");
                using var launcher=Process.Start(new ProcessStartInfo("vivaldi-ai-bridge://start"){UseShellExecute=true,WindowStyle=ProcessWindowStyle.Hidden});
                for(int i=0;i<10;i++){await Task.Delay(350,token);if(await Healthy(token))break;}
                if(!await Healthy(token))throw new PanelError("The local bridge is offline. Start it in Vivaldi AI Panel.");
            }
            lastHealth=DateTime.UtcNow;
        }finally{startup.Release();}
    }
    static async Task<HttpResponseMessage> Send(Provider? provider,string path,object? body,CancellationToken token,string? testKey=null,ReplyInfo? info=null)
    {
        bool external=provider==Provider.Cohere;
        if(!external)await EnsureBridge(token);
        string secret=external?testKey??CohereKey():Config(store,"bridgeToken");
        if(string.IsNullOrWhiteSpace(secret))throw new PanelError(external?"Add your Cohere API key in Connections.":"Pair the Vivaldi AI Panel bridge first.");
        using var req=new HttpRequestMessage(body==null?HttpMethod.Get:HttpMethod.Post,(external?Cohere:Bridge)+path);
        req.Headers.Authorization=new AuthenticationHeaderValue("Bearer",secret);
        if(path is "/api/reach/chat" or "/v2/chat")req.Headers.Accept.Add(new("text/event-stream"));
        if(provider==Provider.REACH){
            var reach=Config(auth,"reach-subscription","key");
            if(reach.Length==0)throw new PanelError("Sign in to REACH Subscription in OpenCode.");
            req.Headers.Add("X-Reach-Token",reach);
        }
        if(body!=null)req.Content=JsonContent.Create(body);
        HttpResponseMessage response;
        try{response=await (external?remote:local).SendAsync(req,HttpCompletionOption.ResponseHeadersRead,token);}
        catch(HttpRequestException){if(!external)lastHealth=default;throw;}
        if(info!=null){
            info.Http=(int)response.StatusCode;
            if(response.Headers.TryGetValues("x-request-id",out var values)&&values.FirstOrDefault() is {Length:>0 and <=180} id)
                info.RequestId=id;
        }
        if(response.IsSuccessStatusCode)return response;
        var status=response.StatusCode;
        response.Dispose();
        var where=provider?.ToString()??"Vivaldi";
        throw new PanelError(status switch{
            HttpStatusCode.TooManyRequests=>where+" is rate limited. Try again later.",
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden=>where+" needs a valid sign-in or key.",
            _=>$"{where} returned HTTP {(int)status}. Try refreshing its models."
        });
    }
    internal static async Task<JsonNode> Rpc(string method,object args,CancellationToken token){
        using var response=await Send(null,"/api/mcp",new {jsonrpc="2.0",id=1,method,@params=args},token);
        var reply=await response.Content.ReadFromJsonAsync<JsonNode>(token);
        if(reply?["result"] is not JsonNode result)throw new PanelError("Vivaldi could not complete this tool call.");
        return result;
    }
    internal static async Task<string> Call(string name,JsonObject args,CancellationToken token)
    {
        var result=await Rpc("tools/call",new {name,arguments=args},token);
        string content=result["content"]?[0]?["text"]?.GetValue<string>()??"";
        if(name.StartsWith("vivaldi_")&&(name.EndsWith("_tab")||name is "vivaldi_list_tabs" or "vivaldi_read_page" or "vivaldi_navigate")){
            if(content.Contains("No response from Vivaldi",StringComparison.OrdinalIgnoreCase)||
                content.Contains("panel did not respond",StringComparison.OrdinalIgnoreCase))
                throw new PanelError("Use Connections → Reconnect Vivaldi tabs and retry.");
            if(content.StartsWith('{')&&JsonNode.Parse(content)?["ok"]?.ToString()=="false")
                throw new PanelError("Check the active Vivaldi web page and the extension's site access.");
        }
        if(result["isError"]?.GetValue<bool>()==true||content.Length==0){
            if(content.Contains("conflict",StringComparison.OrdinalIgnoreCase))throw new PanelError("Calendar conflict. Choose another time or allow overlap.");
            if(content.Contains("consent",StringComparison.OrdinalIgnoreCase))throw new PanelError("Reconnect Google Calendar in Vivaldi AI Panel.");
            throw new PanelError("Vivaldi could not complete the action. Check its connection.");
        }
        return content;
    }
    internal static async Task<Catalog> Models(Provider p,CancellationToken token,string? secret=null)
    {
        string path=p switch{Provider.REACH=>"/api/reach/models",Provider.Cohere=>"/compatibility/v1/models",_=>"/api/models?provider="+p.ToString().ToLowerInvariant()};
        using var response=await Send(p,path,null,token,secret);
        var data=await response.Content.ReadFromJsonAsync<JsonNode>(token);
        if((data?["models"]??data?["data"]) is not JsonArray list)throw new PanelError("No model catalog was returned.");
        return ChatCatalog(p,list,data?["source"]?.ToString()=="fallback"?"Saved model list. Check CLI sign-in.":null);
    }
    internal static Catalog ChatCatalog(Provider provider,JsonArray list,string? issue=null)
    {
        var models=list.Where(x=>x is not JsonObject item||item["capabilities"] is not JsonObject caps||
                caps["chat"] is not JsonValue chat||!chat.TryGetValue<bool>(out var enabled)||enabled)
            .Select(x=>x is JsonObject?x["id"]?.ToString():x?.ToString())
            .OfType<string>().Where(x=>x.Length is >0 and <150&&!x.Contains("embed",StringComparison.OrdinalIgnoreCase)
                &&!x.Contains("rerank",StringComparison.OrdinalIgnoreCase)&&!x.StartsWith("bge-")&&x!="auto"
                &&!x.StartsWith("parse-")&&!x.Contains("transcribe")).Distinct().ToArray();
        // REACH may keep a routing ID when the model behind it changes.
        var names=new Dictionary<string,string>();
        if(provider==Provider.REACH){
            foreach(var item in list.OfType<JsonObject>()){
                if(item["id"]?.ToString() is string id&&models.Contains(id)&&
                    item["name"] is JsonValue value&&value.TryGetValue<string>(out var name)&&
                    name.Trim() is {Length:>0 and <150} label&&!label.Any(char.IsControl))
                    names.TryAdd(id,label);
            }
        }
        return new(models,issue,names);
    }

    internal static Task Chat(Provider p,string model,List<Turn> messages,Action<string> emit,CancellationToken token,ReplyInfo? info=null)
        =>ChatCore(p,model,messages,emit,token,info,false);
    internal static Task DiscordChat(Provider p,string model,List<Turn> messages,Action<string> emit,CancellationToken token)
        =>ChatCore(p,model,messages,emit,token,null,true);
    internal static object ReachPayload(string model,List<Turn> messages,bool discord)=>
        discord?new {messages,model,stream=true,stream_options=new {include_usage=true},tool_choice="none"}
               :new {messages,model,stream=true,stream_options=new {include_usage=true}};
    static async Task ChatCore(Provider p,string model,List<Turn> messages,Action<string> emit,CancellationToken token,ReplyInfo? info,bool discord)
    {
        if(string.IsNullOrWhiteSpace(model))throw new PanelError("Choose a chat model first.");
        if(p is Provider.Codex or Provider.Devin){
            await BridgeChat(p,model,messages,emit,token,info);return;
        }
        string url=p==Provider.Cohere?"/v2/chat":"/api/reach/chat";
        object payload=p==Provider.REACH?ReachPayload(model,messages,discord)
            :new {messages,model,stream=true};
        await StreamChat(p,url,payload,emit,token,info);
    }
    internal static async Task NativeChat(NemotronSession session,string model,List<Turn> messages,ToolTrace? result,
        Action<string> emit,CancellationToken token,ReplyInfo info)
    {
        var request=session.Request(model,messages,result);
        await StreamChat(Provider.REACH,"/api/reach/chat",request,emit,token,info,session.Call);
    }
    static async Task StreamChat(Provider p,string url,object payload,Action<string> emit,CancellationToken token,
        ReplyInfo? info,NativeCall? call=null)
    {
        using var response=await Send(p,url,payload,token,info:info);
        await using var body=await response.Content.ReadAsStreamAsync(token);
        using var reader=new StreamReader(body);
        await StreamReply(reader,emit,token,info,call);
    }
    // Reuse the extension's signed-in adapters with a private stdio pipe. No new
    // listener, chat on a command line, alternate server, or credential copy.
    static async Task BridgeChat(Provider p,string model,List<Turn> messages,Action<string> emit,CancellationToken token,ReplyInfo? info)
    {
        string node=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"nodejs","node.exe");
        if(!File.Exists(SharedCode)||!File.Exists(node))throw new PanelError("The Vivaldi chat adapter or Node.js is missing.");
        var cfg=new ProcessStartInfo(node){
            WorkingDirectory=Path.GetDirectoryName(SharedCode)!,UseShellExecute=false,CreateNoWindow=true,
            RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,
            StandardInputEncoding=new UTF8Encoding(false),StandardOutputEncoding=Encoding.UTF8
        };
        cfg.ArgumentList.Add(SharedCode);cfg.ArgumentList.Add("--maple-chat");cfg.ArgumentList.Add("--loopback");
        using var child=Process.Start(cfg)??throw new PanelError("Could not start the local chat adapter.");
        void Stop(){try{if(!child.HasExited)child.Kill(true);}catch(Exception e)when(e is InvalidOperationException or System.ComponentModel.Win32Exception){}}
        using var cancel=token.Register(Stop);
        try{
            var drain=child.StandardError.BaseStream.CopyToAsync(Stream.Null);
            await child.StandardInput.WriteAsync(JsonSerializer.Serialize(new {provider=p.ToString().ToLowerInvariant(),model,messages}).AsMemory(),token);
            child.StandardInput.Close();
            await StreamReply(child.StandardOutput,emit,token,info);
            await child.WaitForExitAsync(token);await drain;
            if(child.ExitCode!=0)throw new PanelError("The local chat adapter exited unexpectedly.");
        }finally{Stop();}
    }
    internal static async Task StreamReply(TextReader reader,Action<string> emit,CancellationToken token,ReplyInfo? info=null,NativeCall? call=null)
    {
        bool any=false,finished=false;
        while(await reader.ReadLineAsync(token) is string line){
            line=line.TrimStart();
            if(line.StartsWith("data:",StringComparison.Ordinal))line=line[5..].TrimStart();
            if(line=="[DONE]"){finished=true;call?.Complete(token);break;}
            if(!line.StartsWith('{'))continue;
            var obj=JsonNode.Parse(line);
            if(obj is JsonObject data)info?.Observe(data);
            string? type=obj?["type"]?.ToString();
            if(type=="error"||obj?["error"]!=null){
                // Keep raw provider diagnostics (which may include prompts) out of chat and exports.
                string? code=(obj?["error"] as JsonObject)?["code"]?.ToString();
                throw new PanelError(code switch{
                    "provider_stream_error" or "stream_interrupted" or "invalid_provider_stream" or "empty_stream"
                        =>$"The provider could not finish the stream ({code}). Check usage before retrying.",
                    "codegpt_unavailable" or "model_unavailable" or "provider_unavailable" or "upstream_error" or "upstream_unavailable" or "provider_error"
                        =>$"The selected model is unavailable ({code}). Retry later or select another model.",
                    "rate_limit" or "rate_limited" or "rate_limit_exceeded"=>"The model reached a rate limit. Try again later.",
                    _=>"The provider rejected this turn. Check the model, sign-in and usage limits."
                });
            }
            if(type is "message-end" or "done"){finished=true;break;}
            string? part=null;
            if(type=="delta")part=obj?["delta"]?.ToString();
            else if(type=="content-delta")part=obj?["delta"]?["message"]?["content"]?["text"]?.ToString();
            else if(obj?["choices"] is JsonArray choices&&choices.Count!=0){
                call?.Read(choices);
                var first=choices[0];
                var content=first?["delta"]?["content"]??first?["message"]?["content"]??first?["delta"]?["refusal"];
                part=content is JsonArray blocks
                    ?string.Concat(blocks.OfType<JsonObject>().Where(b=>b["type"]?.ToString() is "text" or "output_text").Select(b=>b["text"]?.ToString()))
                    :(content as JsonValue)?.ToString();
                if(first?["finish_reason"]!=null||first?["message"]!=null)finished=true;
            }
            if(!string.IsNullOrEmpty(part)){info?.Text(part);emit(part);any=true;}
        }
        if(call?.HasCall==true){call.EnsureComplete();return;}
        if(!any||!finished)throw new PanelError(any?"The response ended early. The partial text was kept.":"The model did not return text. Choose another model or reconnect.");
    }
}
