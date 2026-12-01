using System.Drawing.Drawing2D;
using System.Reflection;
using Microsoft.Win32;
using static WinDoeMover.NativeMethods;

namespace WinDoeMover;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var mutex = new Mutex(true, @"Local\WinDoeMover.SingleInstance", out bool first);
        if (!first) return;

        ApplicationConfiguration.Initialize();
        using var ctx = new TrayContext();
        Application.Run(ctx);
    }
}

internal sealed class TrayContext : ApplicationContext
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppName = "WinDoeMover";

    private readonly NotifyIcon _tray;
    private readonly ContextMenuStrip _menu = new();
    private readonly Icon _icon;

    public TrayContext()
    {
        _icon = BuildIcon();
        _menu.Opening += (_, _) => Rebuild();

        _tray = new NotifyIcon
        {
            Icon = _icon,
            Text = "WinDoeMover",
            ContextMenuStrip = _menu,
            Visible = true,
        };
        // Left click opens the same menu.
        _tray.MouseUp += (_, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            typeof(NotifyIcon)
                .GetMethod("ShowContextMenu", BindingFlags.Instance | BindingFlags.NonPublic)!
                .Invoke(_tray, null);
        };
    }

    private void Rebuild()
    {
        _menu.Items.Clear();
        var screens = WindowService.GetScreens();
        var windows = WindowService.GetWindows();

        if (windows.Count == 0)
            _menu.Items.Add(new ToolStripMenuItem("(no windows)") { Enabled = false });

        foreach (var w in windows)
        {
            var current = WindowService.CurrentScreen(w.Handle);
            var item = new ToolStripMenuItem(Escape(Label(w)));
            for (int i = 0; i < screens.Length; i++)
            {
                var s = screens[i];
                var target = s;
                var sub = new ToolStripMenuItem(Escape(ScreenLabel(screens, i)))
                {
                    Checked = s.DeviceName == current.DeviceName,
                };
                sub.Click += (_, _) => Move(new[] { w }, target);
                item.DropDownItems.Add(sub);
            }
            _menu.Items.Add(item);
        }

        _menu.Items.Add(new ToolStripSeparator());

        var all = new ToolStripMenuItem("Move all windows to") { Enabled = windows.Count > 0 };
        for (int i = 0; i < screens.Length; i++)
        {
            var target = screens[i];
            var sub = new ToolStripMenuItem(Escape(ScreenLabel(screens, i)));
            sub.Click += (_, _) => Move(WindowService.GetWindows(), target);
            all.DropDownItems.Add(sub);
        }
        _menu.Items.Add(all);

        _menu.Items.Add(new ToolStripSeparator());

        var startup = new ToolStripMenuItem("Start with Windows") { Checked = IsStartupEnabled() };
        startup.Click += (_, _) => SetStartup(!startup.Checked);
        _menu.Items.Add(startup);

        var exit = new ToolStripMenuItem("Exit");
        exit.Click += (_, _) => ExitThread();
        _menu.Items.Add(exit);
    }

    private static void Move(IEnumerable<WindowInfo> windows, Screen target)
    {
        foreach (var w in windows)
            WindowService.MoveTo(w.Handle, target);
    }

    private static string Label(WindowInfo w)
    {
        string t = w.Title.Length > 55 ? w.Title[..52] + "..." : w.Title;
        return w.Process.Length > 0 ? $"{t}  [{w.Process}]" : t;
    }

    private static string ScreenLabel(Screen[] screens, int i)
    {
        var s = screens[i];
        string primary = s.Primary ? " (primary)" : "";
        return $"Monitor {i + 1}{primary} - {s.Bounds.Width}x{s.Bounds.Height}";
    }

    private static string Escape(string s) => s.Replace("&", "&&");

    private static bool IsStartupEnabled()
    {
        using var k = Registry.CurrentUser.OpenSubKey(RunKey);
        return k?.GetValue(AppName) is string;
    }

    private static void SetStartup(bool on)
    {
        using var k = Registry.CurrentUser.OpenSubKey(RunKey, true);
        if (k is null) return;
        if (on) k.SetValue(AppName, $"\"{Environment.ProcessPath}\"");
        else k.DeleteValue(AppName, false);
    }

    private static Icon BuildIcon()
    {
        int sz = 32;
        using var bmp = new Bitmap(sz, sz);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var pen = new Pen(Color.White, 2);
            using var fill = new SolidBrush(Color.FromArgb(0, 120, 215));
            g.FillRectangle(fill, 1, 6, 13, 20);
            g.DrawRectangle(pen, 1, 6, 13, 20);
            g.DrawRectangle(pen, 18, 6, 13, 20);
            using var arrow = new Pen(Color.White, 2) { EndCap = LineCap.ArrowAnchor };
            g.DrawLine(arrow, 8, 16, 26, 16);
        }
        IntPtr h = bmp.GetHicon();
        try { return (Icon)Icon.FromHandle(h).Clone(); }
        finally { DestroyIcon(h); }
    }

    protected override void ExitThreadCore()
    {
        _tray.Visible = false;
        _tray.Dispose();
        _menu.Dispose();
        _icon.Dispose();
        base.ExitThreadCore();
    }
}
