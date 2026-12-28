using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace MapleBar;

// Exercise the actual visible preview without switching the user's input
// desktop. Enumerate only this new desktop and target only the child PID.
internal static partial class BloodReference
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Startup
    {
        public int size;
        public string? reserved, desktop, title;
        public int x, y, width, height, columns, rows, fill, flags;
        public short show, reservedSize;
        public nint reservedBytes, input, output, error;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Child { public nint process, thread; public int pid, tid; }
    [StructLayout(LayoutKind.Sequential)]
    struct Bounds { public int left, top, right, bottom; }
    delegate bool WindowVisitor(nint window, nint context);

    [DllImport("user32", CharSet=CharSet.Unicode, SetLastError=true)]
    static extern nint CreateDesktop(string name, nint device, nint mode, int flags, uint access, nint security);
    [DllImport("user32")] static extern bool CloseDesktop(nint desktop);
    [DllImport("kernel32", CharSet=CharSet.Unicode, SetLastError=true)]
    static extern bool CreateProcess(string program, StringBuilder args, nint processSecurity, nint threadSecurity,
        bool inherit, uint flags, nint environment, string? cwd, ref Startup info, out Child child);
    [DllImport("kernel32")] static extern bool CloseHandle(nint handle);
    [DllImport("kernel32")] static extern bool GetExitCodeProcess(nint handle, out uint code);
    [DllImport("user32")] static extern bool EnumDesktopWindows(nint desktop, WindowVisitor visit, nint context);
    [DllImport("user32")] static extern bool EnumChildWindows(nint parent, WindowVisitor visit, nint context);
    [DllImport("user32", CharSet=CharSet.Unicode)]
    static extern int GetClassName(nint window, StringBuilder name, int capacity);
    [DllImport("user32", CharSet=CharSet.Unicode, SetLastError=true)]
    static extern nint SendMessageTimeout(nint window, int message, nint w, StringBuilder text,
        uint flags, uint timeout, out nuint result);
    [DllImport("user32")] static extern bool IsWindowVisible(nint window);
    [DllImport("user32")] static extern uint GetWindowThreadProcessId(nint window, out int pid);
    [DllImport("user32", CharSet=CharSet.Unicode)] static extern int GetWindowText(nint window, StringBuilder title, int length);
    [DllImport("user32")] static extern bool GetWindowRect(nint window, out Bounds bounds);
    [DllImport("user32", CharSet=CharSet.Unicode, SetLastError=true)]
    static extern bool PostMessage(nint window, int message, nint w, nint l);

    static void Preview(string program)
    {
        string path = Path.GetFullPath(program);
        string name = "MaplePreview" + Guid.NewGuid().ToString("N");
        nint desk = CreateDesktop(name, 0, 0, 0, 0x1ff, 0);
        if (desk == 0) throw new Win32Exception();
        try {
            var info = new Startup { size = Marshal.SizeOf<Startup>(), desktop = name };
            bool portable = Path.GetFileName(path).Equals("MapleBarPreview.exe", StringComparison.OrdinalIgnoreCase);
            var command = new StringBuilder($"\"{path}\"");
            if (!portable) command.Append(" --preview");
            if (!CreateProcess(path, command, 0, 0, false, 0x08000000,
                    0, Path.GetDirectoryName(path), ref info, out var child)) throw new Win32Exception();
            CloseHandle(child.thread);
            using var handle = new Microsoft.Win32.SafeHandles.SafeProcessHandle(child.process, true);
            using var process = Process.GetProcessById(child.pid);
            try {
                (nint, Bounds) Find(string caption)
                {
                    var timer = Stopwatch.StartNew();
                    while (timer.ElapsedMilliseconds < 8000 && !process.HasExited) {
                        nint found = 0;
                        Bounds rect = default;
                        EnumDesktopWindows(desk, (h, _) => {
                            GetWindowThreadProcessId(h, out int owner);
                            if (owner != child.pid || !IsWindowVisible(h)) return true;
                            var text = new StringBuilder(160);
                            GetWindowText(h, text, text.Capacity);
                            if (text.ToString() != caption || !GetWindowRect(h, out rect) ||
                                rect.right <= rect.left + 5 || rect.bottom <= rect.top + 5) return true;
                            found = h;
                            return false;
                        }, 0);
                        if (found != 0) return (found, rect);
                        Thread.Sleep(50);
                    }
                    throw new InvalidOperationException($"Preview did not show {caption}.");
                }
                static void Click(nint h, int x, int y)
                {
                    if (!PostMessage(h, 0x202, 0, (y << 16) | x)) throw new Win32Exception();
                }
                var (top, bar) = Find("Maple Bar · Blood preview");
                if (process.Modules.Cast<ProcessModule>().Any(m =>
                        m.ModuleName.Equals("coreclr.dll", StringComparison.OrdinalIgnoreCase) ||
                        m.ModuleName.Equals("clr.dll", StringComparison.OrdinalIgnoreCase)))
                    throw new InvalidOperationException("Native preview loaded a managed runtime.");
                var (side, rail) = Find("Maple Sidebar");
                int unit = rail.right - rail.left;
                int width = bar.right - bar.left;
                if (unit < 16 || width < 400 || bar.bottom != rail.top) throw new InvalidOperationException("Bar geometry failed.");
                Click(side, unit / 2, unit * 2 / 3);
                var (chat, panel) = Find("Maple AI");
                if (panel.left != rail.right || panel.top != rail.top || panel.bottom != rail.bottom)
                    throw new InvalidOperationException("The preview panel did not align with the sidebar.");
                nint Field(string expected, nint skip = 0, nint retiring = 0, nint parent = 0, bool prefix = false)
                {
                    var timer = Stopwatch.StartNew();
                    while (timer.ElapsedMilliseconds < 5000 && !process.HasExited) {
                        nint found = 0;
                        EnumChildWindows(parent == 0 ? chat : parent, (h, context) => {
                            if (h == skip || h == retiring || !IsWindowVisible(h)) return true;
                            GetWindowThreadProcessId(h, out int pid);
                            var name = new StringBuilder(32);
                            if (pid != child.pid || GetClassName(h, name, name.Capacity) == 0 ||
                                !name.ToString().Equals("Edit", StringComparison.OrdinalIgnoreCase)) return true;
                            var text = new StringBuilder(128);
                            if (SendMessageTimeout(h, 0x000d, text.Capacity, text, 2, 500, out _) == 0 ||
                                (prefix ? !text.ToString().StartsWith(expected, StringComparison.Ordinal) : text.ToString() != expected)) return true;
                            found = h;
                            return false;
                        }, 0);
                        if (found != 0) return found;
                        Thread.Sleep(40);
                    }
                    throw new InvalidOperationException("Preview command field did not reach the expected state.");
                }
                static void Type(nint field, string sample)
                {
                    foreach (char ch in sample) {
                        if (!PostMessage(field, 0x102, ch, 0)) throw new Win32Exception();
                    }
                }
                var composer = Field("");
                Type(composer, "Pending draft");
                Field("Pending draft");
                Click(chat, unit * 38 / 24, panel.bottom - panel.top - unit * 32 / 24);
                var query = Field("/tools");
                Type(query, "/mail rec");
                Field("/mail rec");
                if (!PostMessage(query, 0x100, 9, 0)) throw new Win32Exception();
                Field("/mail recent ");
                if (!PostMessage(query, 0x100, 13, 0)) throw new Win32Exception();
                var count = Field("", composer, query);
                Type(count, "5");
                Field("5");
                if (!PostMessage(count, 0x100, 27, 0)) throw new Win32Exception();
                if (Field("Pending draft") != composer) throw new InvalidOperationException("The composer was replaced.");
                Click(chat, panel.right - panel.left - unit * 204 / 24, unit * 27 / 24);
                Click(chat, unit * 3, unit * 6);
                for (int step = 0; step < 4; step++)
                    if (!PostMessage(chat, 0x100, 40, 0)) throw new Win32Exception();
                if (!PostMessage(chat, 0x100, 13, 0)) throw new Win32Exception();
                var address = Field("https://example.test/v1");
                if (!PostMessage(address, 0x100, 27, 0) || !PostMessage(chat, 0x100, 27, 0)) throw new Win32Exception();
                if (Field("Pending draft") != composer) throw new InvalidOperationException("Connection page lost the draft.");
                int Dip(int n) => n * unit / 24;
                Click(chat, Dip(38), panel.bottom - panel.top - Dip(32));
                var search = Field("/tools");
                Type(search, "/goal");
                Field("/goal");
                if (!PostMessage(search, 0x100, 13, 0)) throw new Win32Exception();
                var goal = Field("", composer, search);
                Type(goal, "Check the build");
                Field("Check the build");
                Click(chat, panel.right - panel.left - Dip(57), panel.bottom - panel.top - Dip(39));
                if (Field("Pending draft") != composer) throw new InvalidOperationException("Start draft overwrote existing text.");
                Click(chat, panel.right - panel.left - Dip(240), Dip(27));
                Click(chat, Dip(50), Dip(182));
                int row = Math.Clamp(((panel.bottom - panel.top) * 24 / unit - 246) / 9, 20, 54);
                Click(chat, Dip(50), Dip(140 + row * 4));
                Field("The preview uses sample helpers.");
                Click(chat, panel.right - panel.left - Dip(50), Dip(80));
                if (Field("Pending draft") != composer) throw new InvalidOperationException("Diagnostics lost the draft.");
                Click(chat, panel.right - panel.left - Dip(122), Dip(26));
                Click(chat, panel.right - panel.left - Dip(120), Dip(78));
                Click(chat, (panel.right - panel.left) / 2, panel.bottom - panel.top - Dip(106));
                var usage = Field("Requests   0", composer, prefix: true);
                if (!PostMessage(usage, 0x100, 27, 0)) throw new Win32Exception();
                Click(chat, panel.right - panel.left - Dip(53), Dip(80));
                Click(chat, panel.right - panel.left - Dip(53), Dip(80));
                if (Field("Pending draft") != composer) throw new InvalidOperationException("Usage lost the draft.");
                Click(side, unit / 2, Dip(45));
                var (calendar, planner) = Find("Calendar");
                // The panel title changes before its next layout pass. Check the same
                // window again until the sidebar and calendar have finished refitting.
                if (calendar != chat || !SpinWait.SpinUntil(() =>
                        GetWindowRect(side, out rail) && GetWindowRect(calendar, out planner) &&
                        planner.left == rail.right && planner.top == rail.top && planner.bottom == rail.bottom &&
                        planner.right > planner.left && planner.bottom > planner.top, 2500))
                    throw new InvalidOperationException($"Calendar alignment failed. Same window {calendar == chat}, rail {rail.right}/{rail.top}/{rail.bottom}, panel {planner.left}/{planner.top}/{planner.bottom}.");
                Click(calendar, Dip(150), planner.bottom - planner.top - Dip(30));
                Click(calendar, Dip(63), Dip(198));
                var (eventWindow, _) = Find("New event");
                Field("08:00", parent: eventWindow);
                Field("09:00", parent: eventWindow);
                Click(eventWindow, Dip(143), Dip(391));
                var durationField = Field("08:30", parent: eventWindow);
                Click(eventWindow, Dip(168), Dip(291));
                if (!SpinWait.SpinUntil(() => !IsWindowVisible(durationField), 2500))
                    throw new InvalidOperationException("The date picker did not open.");
                if (!PostMessage(eventWindow, 0x100, 27, 0)) throw new Win32Exception();
                var endField = Field("08:30", parent: eventWindow);
                if (!PostMessage(endField, 0x100, 27, 0)) throw new Win32Exception();
                if (!SpinWait.SpinUntil(() => !IsWindowVisible(eventWindow), 2500))
                    throw new InvalidOperationException("The unsaved event did not close.");
                Click(side, unit / 2, Dip(16));
                Find("Maple AI");
                if (Field("Pending draft") != composer) throw new InvalidOperationException("Calendar lost the draft.");
                Click(side, unit / 2, unit * 85 / 24);
                var (editor, _) = Find("New note");
                if (!PostMessage(editor, 0x100, 27, 0)) throw new Win32Exception();
                Click(top, width - 8, (bar.bottom - bar.top) / 2);
                if (!process.WaitForExit(8000) || !GetExitCodeProcess(handle.DangerousGetHandle(), out uint code) || code != 0)
                    throw new InvalidOperationException("Exit preview did not close cleanly.");
                Console.WriteLine($"Visible Blood preview passed on a separate desktop. Bar {width}, sidebar {unit}, chat {panel.right - panel.left}, tool search, form, connections, goal, diagnostics, history, usage, week view, date picker, duration, draft, note editor and exit.");
            } finally {
                if (!process.HasExited) process.Kill();
            }
        } finally {
            CloseDesktop(desk);
        }
    }
}
