using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MapleBar;

internal static class ChatChecks
{
    sealed class SampleTime:TimeProvider
    {
        public long Now;
        public override long TimestampFrequency=>1000;
        public override long GetTimestamp()=>Now;
        public override DateTimeOffset GetUtcNow()=>DateTimeOffset.UtcNow.AddMilliseconds(Now);
    }
    internal static ReplyInfo Example(List<Turn> messages){
        var clock=new SampleTime();
        var r=new ReplyInfo(Provider.REACH,"deepseek-v4.1-flash",messages,42,clock){Http=200};
        clock.Now=314;
        r.Observe(JsonNode.Parse("""{"model":"deepseek-v4.1-flash","id":"example-01","choices":[{"delta":{}}]}""")!.AsObject());
        r.Text("I can check processor load, available memory and GPU usage first.");
        clock.Now=1250;
        r.Observe(JsonNode.Parse("""{"timings":{"generation_ms":720,"time_to_first_token_ms":280}}""")!.AsObject());
        r.Observe(JsonNode.Parse("""{"choices":[{"finish_reason":"stop"}],"usage":{"prompt_tokens":1248,"completion_tokens":36,"total_tokens":1284,"prompt_tokens_details":{"cached_tokens":768},"completion_tokens_details":{"reasoning_tokens":4}}}""")!.AsObject());
        r.End("Complete");return r;
    }
    internal static void Run(Action<bool,string> test)
    {
        // Exercise the deployed assembly without touching a mailbox or a model.
        const string benchmark="run a pc benchmark";
        var workload=DirectCommand.Parse(benchmark);
        test(workload?.Name=="pc_gpu"&&workload.Field("action")=="benchmark"&&workload.Args.Count==1&&
            DirectCommand.Parse("do not run a PC benchmark")==null,"PC benchmark selects only the fixed GPU workload");
        var command=new ToolTurn(benchmark,DesktopTools.Builtins);
        test(command.Focus=="pc_gpu"&&command.MissingCall("Benchmark running... Vulkan FP32 + memory score coming up.",false)&&
            !command.MissingCall("GPU performance report",true),"No benchmark claim without a result");
        test(DesktopTools.Builtins.All(t=>{
            var turn=new ToolTurn("Invoke "+t.Name,DesktopTools.Builtins);
            return turn.Named==t.Name&&turn.MissingCall("Done.",false)&&!turn.MissingCall("Done.",true);
        }),"Every registered local tool needs action evidence");
        var fixture=new ToolSpec("atlas_list_widgets","","List widgets"){ReadOnly=true};
        test(new ToolTurn("List my Atlas widgets",[fixture]).ListRead==fixture.Name&&
            new ToolTurn("List my Atlas widgets",[fixture with{ReadOnly=false}]).ListRead==null,
            "Read-only catalog metadata required for an exact listing");
        const string ask="check and review my emails";
        const string listing="""
            {"folder":"INBOX","total":2,"unseen":1,"messages":[
              {"uid":9,"subject":"Orchid proof","from":"Test Studio","snippet":"Approve by Friday."},
              {"uid":8,"subject":"Newsletter","from":"Fixture News","snippet":"No action."}]}
            """;
        var inbox=new NemotronSession([new("vivaldi_mail_list_messages","folder,limit,snippets","Inbox")],ask,true);
        var direct=inbox.DirectRead!;
        test(direct.Name=="vivaldi_mail_list_messages"&&direct.Field("limit")=="5"&&direct.Field("folder")=="INBOX",
            "Nemotron inbox request selects one bounded read");
        var read=new ToolTrace(direct,null,"You");read.Begin(true);read.End("Completed",NemotronSession.InboxResult(direct,listing));
        var request=JsonSerializer.SerializeToNode(inbox.Request(NemotronSession.ModelId,
            [new("system","test"),new("assistant","Previous private PC sample"),new("user",ask)],read))!;
        var sequence=request["messages"]!.AsArray();
        test(sequence.Count==4&&sequence[1]!["content"]!.ToString()==ask&&sequence[3]!["role"]!.ToString()=="tool"&&
            sequence[2]!["tool_calls"]![0]!["id"]!.ToString()==sequence[3]!["tool_call_id"]!.ToString()&&
            request["tools"]==null&&request["tool_choice"]!.ToString()=="none"&&!request.ToJsonString().Contains("Previous private PC"),
            "Nemotron inbox review has one linked result, no prior data or follow-up tools");
        var valid=inbox.Reply("Approve the Orchid proof by Friday. The newsletter is informational.");
        test(!inbox.LocalExcerpt&&valid.Action==null&&valid.Text.Contains("1 unread in inbox")&&valid.Text.Contains("Orchid"),
            "Inbox review preserves grounded output and counts");
        foreach(string bad in new[]{"Sure thing! Let me check your mailbox messages.","Both are unread.","Orchid proof is due today."}){
            var safe=inbox.Reply(bad);
            test(safe.Action==null&&inbox.LocalExcerpt&&!safe.Text.Contains(bad)&&safe.Text.Contains("Friday")&&safe.Text.Contains("1 unread in inbox"),
                "Inbox review replaces unsupported summary with verified excerpts");
        }
        ReplyInfo Read(Provider provider,string events){
            var time=new SampleTime();
            var reply=new ReplyInfo(provider,"sample",[new("user","test")],0,time);
            time.Now=1000;
            MapleLink.StreamReply(new StringReader(events),_=>{},default,reply).GetAwaiter().GetResult();
            reply.End("Complete");return reply;
        }
        var reach=Read(Provider.REACH,"""
            data: {"id":"r1","model":"served","choices":[{"delta":{"content":"answer"}}]}
            data: {"choices":[{"finish_reason":"stop","delta":{}}]}
            data: {"choices":[],"usage":{"prompt_tokens":22,"completion_tokens":9,"total_tokens":31,"prompt_tokens_details":{"cached_tokens":14},"completion_tokens_details":{"reasoning_tokens":3}}}
            data: [DONE]
            """);
        test(reach.Input==22&&reach.Output==9&&reach.TotalCount==31&&reach.Counters.Count==2&&reach.Finish=="stop"&&
            reach.Model=="served"&&reach.Id=="r1"&&reach.Chunks==1&&reach.Characters==6,"REACH usage after finish with empty choices");
        test(reach.TokensPerSecond==null&&reach.Speed=="— t/s"&&reach.Delivery=="One batch",
            "one batch without generation timing has no measurable output speed");
        var partial=Read(Provider.REACH,"""
            data: {"choices":[{"delta":{"content":"maple"},"finish_reason":"stop"}],"timings":{"generation_ms":90,"time_to_first_token_ms":123,"output_tokens":9,"predicted_per_second":100.0,"token_count_source":"estimated"}}
            data: [DONE]
            """);
        test(partial.Output==null&&partial.OutputCount==9&&partial.ApproximateTotal&&partial.ServerSpeed.StartsWith("~")&&
            partial.GenerationRate==100&&partial.ServerFirstMs==123&&partial.GenerationMs==90,"separate REACH server timing and marked estimates");
        test(partial.TokensPerSecond==100&&partial.Speed.StartsWith("~")&&partial.TextRate==null&&partial.Delivery=="One batch",
            "one batch uses the server generation rate, excluding prompt time");
        var timer=new SampleTime();
        var grouped=new ReplyInfo(Provider.REACH,"example",[],0,timer);
        timer.Now=2900;grouped.Text("12345678");grouped.Text("1234");
        timer.Now=2952;grouped.Text("1234");
        test(grouped.Chunks==3&&grouped.ArrivalWindows==2&&grouped.TokensPerSecond==null&&grouped.Delivery=="Burst",
            "52 ms burst has no invented visible speed");
        timer.Now=3400;grouped.Text("1234");
        test(grouped.TokensPerSecond==4&&grouped.SpeedSource=="Stream","live rate omits the first batch and prompt wait");
        timer.Now=4000;
        grouped.Observe(JsonNode.Parse("""{"usage":{"completion_tokens":80,"completion_tokens_details":{"reasoning_tokens":64}}}""")!.AsObject());
        grouped.End("Complete");
        test(grouped.TokensPerSecond==4&&grouped.TextRate==4&&grouped.TextSpanMs==500&&grouped.TextSpeed.StartsWith("~")&&
            grouped.Delivery=="Streamed","trailing time, reasoning and usage do not inflate or slow the visible rate");
        foreach(var provider in Enum.GetValues<Provider>()){
            ReplyInfo Stream(long delay,long tail){
                var time=new SampleTime{Now=0};
                var r=new ReplyInfo(provider,"test",[],0,time);
                time.Now=delay;r.Text("first group");
                time.Now+=200;r.Text("more");
                time.Now+=300;r.Text("data");
                time.Now+=tail;r.End("Complete");return r;
            }
            var fast=Stream(0,0);var delayed=Stream(10000,5000);
            test(fast.TokensPerSecond==4&&delayed.Speed==fast.Speed&&delayed.ElapsedMs==15500&&delayed.FirstMs==10000,
                provider+" output speed ignores 10 seconds of prefill and 5 seconds of cleanup");
        }
        var measured=Read(Provider.REACH,"""
            data: {"choices":[{"delta":{"content":"ready"},"finish_reason":"stop"}],"usage":{"completion_tokens":36,"generation_tokens_per_second":125.5}}
            data: [DONE]
            """);
        test(measured.TokensPerSecond==125.5&&measured.SpeedSource=="Server"&&!measured.Speed.StartsWith("~"),
            "explicit provider generation rate works without client timing");
        var seconds=Read(Provider.REACH,"""
            data: {"choices":[{"message":{"content":"ready"}}],"usage":{"prompt_tokens":8000,"completion_tokens":15,"generation_duration":0.25}}
            """);
        test(seconds.TokensPerSecond==60&&seconds.GenerationMs==250,"provider generation seconds exclude prompt processing");
        var predicted=Read(Provider.REACH,"""
            data: {"choices":[{"message":{"content":"ready"}}],"timings":{"predicted_n":4,"predicted_ms":62.5,"prompt_ms":9200,"prompt_per_second":800}}
            """);
        test(predicted.TokensPerSecond==64&&predicted.Output==4,"native decode timing keeps prompt count and speed separate");
        var noDecode=Read(Provider.REACH,"""
            data: {"choices":[{"message":{"content":"ready"}}],"usage":{"completion_tokens":18,"tokens_per_second":9,"tokens_per_second_source":"elapsed"},"timings":{"elapsed_ms":2000,"generation_ms":0}}
            """);
        test(noDecode.TokensPerSecond==null,"generic elapsed rate and zero generation time cannot supply output speed");
        var watch=new SampleTime{Now=2000};
        var clean=new ReplyInfo(Provider.Codex,"sample",[],0,watch);
        watch.Now+=9000;clean.Text("a");
        watch.Now+=250;clean.Text("b");
        watch.Now+=250;clean.Text("c");
        watch.Now+=5000;clean.Observe(JsonNode.Parse("""{"usage":{"output_tokens":3}}""")!.AsObject());
        clean.End("Complete");
        test(clean.TokensPerSecond==4&&clean.TextSpanMs==500&&clean.Speed.StartsWith("~"),
            "three separately timed tokens contain two decode intervals");
        var chatModels=MapleLink.ChatCatalog(Provider.REACH,JsonNode.Parse("""[{"id":"flash"},{"id":"master-orchestrator","capabilities":{"chat":true}},{"id":"d3-nano","capabilities":{"chat":false}},"bge-m3","bge-reranker-v2-m3","flash"]""")!.AsArray()).Models;
        test(chatModels.SequenceEqual(["flash","master-orchestrator"]),"only chat-capable models appear, with orchestrators retained");
        var listed=JsonNode.Parse("""[{"id":"nemotron-cascade-3-30b-a3b","name":"Nemotron Cascade 3"},{"id":"qwen4-35b-sample","name":"Qwen4 (NVIDIA)"},{"id":"blank","name":" "},"plain"]""")!.AsArray();
        var catalog=MapleLink.ChatCatalog(Provider.REACH,listed);
        test(catalog.Models[0]=="nemotron-cascade-3-30b-a3b"&&catalog.Label("nemotron-cascade-3-30b-a3b")=="Nemotron Cascade 3"&&
            catalog.Label("qwen4-35b-sample")=="Qwen4 (NVIDIA)"&&catalog.Label("blank")=="blank"&&
            catalog.Label("plain")=="plain"&&MapleLink.ChatCatalog(Provider.Devin,listed).Label("nemotron-cascade-3-30b-a3b")=="nemotron-cascade-3-30b-a3b",
            "REACH labels stay separate from routing IDs and other providers");
        var repeated=Read(Provider.REACH,"""
              data: {"choices":[{"delta":{"content":[{"type":"reasoning","text":"secret"},{"type":"text","text":"hi"}]}}]}
            data: {"choices":[{"delta":{"content":"hi"}}]}
            data: [DONE]
            """);
        test(repeated.Chunks==2&&repeated.Characters==4,"REACH repeated text and text arrays omit reasoning");
        var rejected=new ReplyInfo(Provider.REACH,"model",[],0);
        try{MapleLink.StreamReply(new StringReader("""data: {"error":{"code":"provider_stream_error","message":"sensitive"}}"""),_=>{},default,rejected).GetAwaiter().GetResult();}
        catch(PanelError e){rejected.End("Failed",e.Message);}
        test(rejected.Problem?.Contains("provider_stream_error")==true&&!rejected.Problem.Contains("sensitive"),
            "REACH error classification excludes raw diagnostics");
        var exact=Read(Provider.REACH,"""
            data: {"choices":[{"message":{"content":"one"}}],"timings":{"output_tokens":1,"token_count_source":"provider"}}
            """);
        test(exact.Output==1&&exact.Input==null&&exact.ApproximateTotal,"exact server output and missing input");
        var cohere=Read(Provider.Cohere,"""
            data: {"type":"message-start","id":"co-1"}
            data: {"type":"content-delta","delta":{"message":{"content":{"text":"maple"}}}}
            data: {"type":"message-end","delta":{"finish_reason":"COMPLETE","usage":{"tokens":{"input_tokens":507,"output_tokens":5},"billed_units":{"input_tokens":11,"output_tokens":3}}}}
            """);
        test(cohere.Input==507&&cohere.TotalCount==512&&cohere.Finish=="COMPLETE"&&cohere.Counters["billed_units.output_tokens"]==3,
            "Cohere terminal event keeps usage and billed units distinct");
        var codex=Read(Provider.Codex,"""
            {"type":"delta","delta":"maple"}
            {"type":"metadata","route":"Codex CLI","usage":{"input_tokens":140,"output_tokens":15,"cached_input_tokens":100,"reasoning_output_tokens":7},"instructions":"do-not-log"}
            {"type":"done"}
            """);
        test(codex.Route=="Codex CLI"&&codex.TotalCount==155&&codex.Counters.Count==2&&!Transcript.Json(codex).Contains("do-not-log"),
            "Codex extra usage fields are never double counted and raw events are excluded");
        var devin=Read(Provider.Devin,"""
            {"type":"metadata","route":"Devin ACP","context":{"used":2048,"size":10000,"cost":0.003,"currency":"USD"}}
            {"type":"delta","delta":"maple"}
            {"type":"metadata","stopReason":"end_turn","usage":{"inputTokens":37,"outputTokens":4,"cachedReadTokens":16,"thoughtTokens":2}}
            {"type":"done"}
            """);
        test(devin.TotalCount==41&&devin.ContextUsed==2048&&devin.ContextSize==10000&&devin.ContextCost!=null&&devin.Finish=="end_turn",
            "Devin session context and cost stay separate from request usage");
        var unknown=Read(Provider.Codex,"""
            {"type":"delta","delta":"abcd12345"}
            {"type":"metadata","usage":{"input_tokens":-1,"output_tokens":"missing"}}
            {"type":"done"}
            """);
        test(unknown.Input==null&&unknown.Output==null&&unknown.OutputCount==3&&unknown.ApproximateTotal,
            "missing and invalid counters use explicit estimates");
        var stopped=new ReplyInfo(Provider.REACH,"model",[],0);
        try{MapleLink.StreamReply(new StringReader("""data: {"choices":[{"delta":{"content":"part"}}]}"""),_=>{},default,stopped).GetAwaiter().GetResult();}
        catch(PanelError e){stopped.End("Failed",e.Message);}
        test(stopped.Outcome=="Failed"&&stopped.Characters==4&&stopped.FirstMs!=null,"partial stream retains timing on failure");
        var full=new ThreadState{Draft="private-draft",Attachment="private-file"};
        for(int i=0;i<40;i++)full.Messages.Add(new(i%2==0?"user":"assistant","message-"+i));
        var trace=new ToolTrace(new("pc_copy",new(){["text"]="local-arg",["api_key"]="private-key"}),null,"You");
        trace.Begin();trace.End("Completed","never-attached");
        full.Messages.Add(new("tool",""){Tool=trace});
        var sample=Example(full.Request([]));
        full.Messages.Add(new("assistant","message-40"){Reply=sample});
        full.Messages.Add(new("user","unsent-duplicate"){Include=false});
        string wire=JsonSerializer.Serialize(full.Request([]));
        test(full.Request([]).Count==14&&full.Request([])[1].content=="message-28"&&!wire.Contains("example-01")&&!wire.Contains("never-attached")
            &&!wire.Contains("local-arg")&&!wire.Contains("unsent-duplicate")&&!wire.Contains("At\"")&&!trace.Arguments.Contains("private-key"),
            "wire stays at 13 turns plus system without tool traces, metadata or duplicate attempts");
        test(sample.TokensPerSecond==50&&sample.ElapsedMs==1250&&sample.FirstMs==314&&sample.TotalCount==1284,
            "generation duration alone supplies 36 tokens in 720 ms and keeps time to first text separate");
        foreach(bool json in new[]{false,true}){
            string copy=Transcript.Export(Provider.REACH,full,json);
            test(copy.Contains("message-0")&&copy.Contains("message-40")&&!copy.Contains("private-")&&!copy.Contains("never-attached")&&
                !copy.Contains("local-arg")&&copy.Contains("pc_copy")&&copy.Contains(sample.Speed)&&!copy.Contains("end-to-end")&&
                (!json||JsonNode.Parse(copy)?["turns"]?.AsArray().Count==43),
                "conversation export beyond 28 entries, excludes private data "+(json?"JSON":"text"));
        }
        var summary=new Transcript([new("assistant","a"){Reply=sample},new("assistant","b"){Reply=unknown}]);
        test(summary.Estimated==1&&summary.Reported==1&&summary.Tokens.StartsWith("~"),"mixed totals are marked approximate");
        test(summary.Speed==sample.Speed&&summary.TimedReplies==1&&summary.Requests==2&&summary.Duration==ReplyInfo.DurationText(2250),
            "untimed replies count toward usage and request duration only");
        var mixed=new Transcript([new("assistant","a"){Reply=sample},new("assistant","b"){Reply=grouped}]);
        test(mixed.TimedReplies==2&&mixed.Speed==$"~{38/1.22:0.0} t/s",
            "conversation uses 38 timed tokens in 1220 ms, weighted by generation duration");
        test(new Transcript([new("assistant","a"){Reply=unknown}]).Speed=="—","no request-time fallback for an untimed conversation");
    }
}
