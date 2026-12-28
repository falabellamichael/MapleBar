using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

namespace MapleBar;

// The reference path uses the actual C# implementation, never a reimplementation of it.
internal static partial class BloodReference
{
    static long Run(string task, string input, int n)
    {
        long total = 0;
        if (task == "resize") {
            for (int i = 0; i < n; i++)
                total += MapleDesk.PanelWidthFor(210 + i % 1300, 300 + i % 2150);
        } else if (task == "preferences") {
            for (int i = 0; i < n; i++) {
                var opt = JsonSerializer.Deserialize<Options>(input)!;
                total += opt.SidePanelWidth + (int)opt.Theme + (opt.Graphs ? 1 : 0);
                opt.Theme = (BarTheme)(i % 11);
                total += (int)opt.Theme + (Paint.IsNight(opt.Theme) ? 1 : 0);
            }
        } else throw new ArgumentException(task);
        return total;
    }

    // Generate the reference from the original menus and field definitions.
    // Only compare identifiers and review flags. No prompt, result or credential is exported.
    static void CommandReference(string folder, bool connected)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(12));
        ToolSpec[] tools = connected
            ? DesktopTools.Catalog(timeout.Token).GetAwaiter().GetResult()
            : [.. DesktopTools.Builtins,
                new("vivaldi_list_events", "since, until, limit", "") { ReadOnly = true },
                new("vivaldi_mail_recent", "n", "") { ReadOnly = true }];
        if (connected && tools.All(t => t.Local)) throw new InvalidOperationException("No connected catalog available.");
        var menu = new SlashCatalog(tools.Append(CurrentWeather.Spec));
        var rows = menu.Roots.Concat(menu.Actions).Select(entry => new {
            path = entry.Path, tool = entry.Tool?.Spec.Name ?? "", operation = entry.Tool?.Operation ?? "",
            fields = entry.Tool?.Fields ?? [], required = entry.Tool?.Required ?? [],
            confirm = entry.Tool?.Confirm ?? false
        });
        using var stream = new FileStream(Path.Combine(folder, "commands.json"), FileMode.CreateNew, FileAccess.Write);
        JsonSerializer.Serialize(stream, rows);
    }

    [STAThread]
    static int Main(string[] args)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        if (args is ["--preview", var program]) { Preview(program); return 0; }
        if (args is ["--commands" or "--connected-commands", var commandFolder]) {
            CommandReference(commandFolder, args[0] == "--connected-commands");
            return 0;
        }
        if (args is ["--audio", var path]) { CheckAudio(path); return 0; }
        if (args is ["--art", var directory]) { Art(directory); return 0; }
        if (args is ["--notebook", var mode, var folder]) {
            var notebook = new Notebook(folder);
            if (mode == "create" && !File.Exists(Path.Combine(folder, "notebook.dpapi"))) {
                _ = new System.Windows.Application();
                notebook.Save("Test note from MapleBar", "Original");
                var sample = Directory.CreateDirectory(Path.Combine(folder, "connections"));
                foreach (var file in new[] { "cohere.dpapi", "api.dpapi" }) {
                    using var stream = new FileStream(Path.Combine(sample.FullName, file), FileMode.CreateNew);
                    stream.Write(ProtectedData.Protect("sample-from-dotnet"u8.ToArray(), null, DataProtectionScope.CurrentUser));
                }
                File.WriteAllText(Path.Combine(sample.FullName, "api-url.txt"), "https://old.example.test/v1");
                const string settings = "settings_recent = [\r\n    [\r\n    \"theme\",\r\n    \"\"\"\r\ntheme = \"dark\"\r\n\"\"\",\r\n42,\r\n],\r\n]\r\n" +
                    "theme = \"light\"  # Mode\r\ntheme_folder=\"Initial\"\r\naccent_color = \"#010203\"\r\n" +
                    "dock_text_color = \"\"\r\ndock_bar_app_theme = false\r\ndock_backdrop_always = false\r\n" +
                    "dock_maximized_backdrop = \"mica\"\r\ndock_backdrop_hide_maximized = true\r\n" +
                    "menu_material = \"auto\"\r\nbackdrop = \"glass\"\r\n[private]\r\ntheme = \"Unrelated\"\r\n";
                File.WriteAllText(Path.Combine(folder, "settings.toml"), settings);
                foreach (var theme in Enum.GetValues<BarTheme>())
                    File.WriteAllText(Path.Combine(folder, $"expected-{(int)theme}.toml"),
                        RustyTheme.UpdateSettings(settings, new Paint(theme)));
                return 0;
            }
            if (mode != "verify") return 2;
            foreach (var file in new[] { "cohere.dpapi", "api.dpapi" }) {
                var sealedKey = File.ReadAllBytes(Path.Combine(folder, "connections", file));
                var plain = ProtectedData.Unprotect(sealedKey, null, DataProtectionScope.CurrentUser);
                try { if (!plain.AsSpan().SequenceEqual("sample-from-blood"u8)) return 4; }
                finally { CryptographicOperations.ZeroMemory(plain); }
            }
            if (File.ReadAllText(Path.Combine(folder, "connections", "api-url.txt")) != "https://new.example.test/v1") return 5;
            Console.WriteLine("C# read both Blood-saved current-user DPAPI keys and the updated API URL.");
            var entries = notebook.Read();
            return entries is [{Title:"New note", Body:"Second entry"}, {Title:"Updated 🍁", Body:"Edited from Blood"}]
                && entries.All(e => e.Start != null && e.LocalId != null)
                && entries[0].LocalId != entries[1].LocalId ? 0 : 3;
        }
        if (args is not ["--measure", var task, var fixture, var count]) return 1;
        if (task == "preferences") _ = new System.Windows.Application();
        var input = File.ReadAllText(fixture);
        int n = int.Parse(count);
        if (n is < 1 or > 10000000) return 1;
        for (int i = 0; i < 3; ++i) _ = Run(task, input, n);
        long start = Stopwatch.GetTimestamp();
        var result = Run(task, input, n);
        var elapsed = Stopwatch.GetElapsedTime(start).Ticks * 100;
        Console.WriteLine($"{result} {elapsed}");
        return 0;
    }
}
