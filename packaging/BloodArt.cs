using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MapleBar;

internal static partial class BloodReference
{
    // Keep original color tables and vector assets as build inputs for the native app.
    static void ExportTheme(string directory, BarTheme theme, Paint paint)
    {
        string key = theme.ToString();
        string path = Path.Combine(directory, ((int)theme).ToString());
        File.WriteAllText(path + ".toml", RustyTheme.Colors(paint));
        var palette = WindhawkPalette.GetTheme(key);
        var styles = new Dictionary<string, object> {
            ["key"] = key,
            ["css"] = WindhawkPalette.BuildDailyCss(palette),
            ["svg"] = WindhawkPalette.BuildDailySvgBase64(palette),
            [WindhawkPalette.TaskbarMod] = WindhawkPalette.TaskbarValues(key),
            [WindhawkPalette.ExplorerMod] = WindhawkPalette.ExplorerValues(key),
            [WindhawkPalette.StartMenuMod] = WindhawkPalette.StartMenuValues(key),
            [WindhawkPalette.NotificationMod] = WindhawkPalette.NotificationValues(key),
            [WindhawkPalette.DynamicIslandMod] = WindhawkPalette.DynamicIslandSettings(key),
            ["dynamicWritable"] = WindhawkPalette.DynamicIslandWritable(),
            ["macWritable"] = WindhawkPalette.MacIslandWritable(key)
        };
        File.WriteAllText(path + ".json", System.Text.Json.JsonSerializer.Serialize(styles));
    }

    // Export the original vector layers at build time. No CLR or WPF is loaded
    // into the native program. Each record is (id, width, height, PBGRA pixels).
    static void Art(string directory)
    {
        Directory.CreateDirectory(directory);
        System.Windows.Media.RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
        _ = new Application();
        foreach (var theme in Enum.GetValues<BarTheme>()) {
            var p = new Paint(theme);
            ExportTheme(directory, theme, p);
            using var file = new BinaryWriter(File.Create(Path.Combine(directory, $"{(int)theme}.atlas")));
            file.Write("MB01"u8);
            void Add(int id, int w, int h, FrameworkElement visual)
            {
                visual.Width = w;
                visual.Height = h;
                visual.Measure(new Size(w, h));
                visual.Arrange(new Rect(0, 0, w, h));
                visual.UpdateLayout();
                var image = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
                image.Render(visual);
                var data = new byte[w * h * 4];
                image.CopyPixels(data, w * 4, 0);
                file.Write(id);
                file.Write(w);
                file.Write(h);
                file.Write(data);
            }
            foreach (var kind in Enum.GetValues<Emblem>()) {
                if (kind != Emblem.Calendar) Add((int)kind, 40, 40, p.Badge(kind, 40));
            }
            // Build a real icon for every day so midnight changes need no static renderer.
            for (int day=1; day<=31; day++) Add(40+day, 40, 40, Calendar(p, day));
            foreach (var c in Enum.GetValues<Channel>())
                Add(10+(int)c, 30, 30, Ui.Icon(c.ToString(), c>=Channel.Download?p.Plot[(int)c]:p.Soft, 30));
            Add(16, 30, 30, Ui.Icon("Bell", p.Text, 30));
            Add(17, 390, 126, new ValleyArt(p));
            Add(18, 1920, 24, new Panorama(p) { ExportDirect=true });
            // Sample different widths because the artwork is responsive.
            int index = 0;
            foreach (int w in new[] { 100, 200, 360, 580, 840, 1300 }) {
                var view = new Panorama(p) { ExportDirect=true, LeftEnd=-5, MidLeft=w+5, MidRight=w-5, RightStart=2*w+5 };
                Add(20+index++, 2*w, 24, view);
            }
            foreach (bool right in new[] { false, true }) {
                foreach (bool scenic in new[] { false, true }) {
                    var side = new SideBar(p, scenic, _ => {}, right);
                    // The launchers remain interactive, independently drawn by Blood.
                    side.Face.Children.RemoveAt(side.Face.Children.Count - 1);
                    side.Content = null;
                    Add(30+(right?2:0)+(scenic?1:0), 24, 1100, side.Face);
                    side.Close();
                }
            }
        }
    }

    static FrameworkElement Calendar(Paint paint, int day)
    {
        return new System.Windows.Controls.Image { Source=LauncherArt.Art(Emblem.Calendar, paint, day) };
    }
}
