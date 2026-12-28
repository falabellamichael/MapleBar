using System.Diagnostics;
using System.IO;
using System.Media;
using System.Text;

namespace MapleBar;

internal static partial class BloodReference
{
    // Compare against the original Windows mixer implementation. The only
    // session that can be written by the Blood probe is this process's own.
    static void CheckAudio(string program)
    {
        const string name = "BloodReference";
        string Probe(int pid, string op) {
            var info = new ProcessStartInfo(Path.GetFullPath(program)) {
                UseShellExecute = false, RedirectStandardOutput = true,
                StandardOutputEncoding = Encoding.UTF8, CreateNoWindow = true,
                ArgumentList = { "--test-audio", pid.ToString(), op }
            };
            using var child = Process.Start(info) ?? throw new InvalidOperationException("Missing audio probe.");
            if (!child.WaitForExit(8000)) {
                child.Kill();
                throw new TimeoutException("Audio probe timed out.");
            }
            var reply = child.StandardOutput.ReadToEnd().Trim();
            if (child.ExitCode != 0) throw new InvalidOperationException($"Audio probe {child.ExitCode} · {reply}");
            return reply;
        }
        string Master() => Speaker.Run(new("pc_audio", new() { ["action"] = "status" }));
        var master = Master();
        if (Probe(0, "status") != master) throw new InvalidOperationException("Default endpoint readings differ.");
        if (Process.GetProcessesByName(name).Length != 1) throw new InvalidOperationException("Ambiguous test host.");
        using var wave = new MemoryStream();
        using (var w = new BinaryWriter(wave, Encoding.ASCII, true)) {
            w.Write("RIFF"u8); w.Write(32036); w.Write("WAVEfmt "u8); w.Write(16);
            w.Write((short)1); w.Write((short)1); w.Write(16000); w.Write(32000);
            w.Write((short)2); w.Write((short)16); w.Write("data"u8); w.Write(32000); w.Write(new byte[32000]);
        }
        wave.Position = 0;
        using var silence = new SoundPlayer(wave);
        silence.Load();
        silence.PlayLooping();
        try {
            Thread.Sleep(750);
            var before = Speaker.Mixer(name);
            void Verify(string op, int level, bool muted) {
                var text = Probe(Environment.ProcessId, op);
                var expected = $"{name} · Windows mixer {level}%, {(muted ? "muted" : "unmuted")}.";
                if (text != expected || Speaker.Mixer(name) != (level, muted))
                    throw new InvalidOperationException($"Silent session mismatch for {op} · {text}");
            }
            Verify("status", before.Level, before.Muted);
            var target = before.Level >= 3 ? before.Level - 3 : before.Level + 3;
            try {
                Verify(target.ToString(), target, before.Muted);
                Verify("mute", target, true);
                Verify("unmute", target, false);
                if (before.Muted) Verify("mute", target, true);
                Verify(before.Level.ToString(), before.Level, before.Muted);
            } finally {
                if (Speaker.Mixer(name) != before) Speaker.Mixer(name, before.Level, before.Muted);
                if (Speaker.Mixer(name) != before) throw new InvalidOperationException("Silent session restoration failed.");
            }
        } finally { silence.Stop(); }
        if (Master() != master) throw new InvalidOperationException("Default endpoint changed during audio verification.");
        Console.WriteLine("Core Audio passed. Original C# and Blood agree on default output, silent session level, mute, unmute and restoration.");
    }
}
