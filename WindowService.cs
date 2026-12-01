using System.Diagnostics;
using System.Text;
using static WinDoeMover.NativeMethods;

namespace WinDoeMover;

internal sealed record WindowInfo(IntPtr Handle, string Title, string Process);

internal static class WindowService
{
    /// <summary>Top-level, user-visible app windows (what Alt+Tab roughly shows).</summary>
    public static List<WindowInfo> GetWindows()
    {
        var result = new List<WindowInfo>();
        uint self = (uint)Environment.ProcessId;

        EnumWindows((hWnd, _) =>
        {
            if (!IsWindowVisible(hWnd)) return true;
            if (GetWindow(hWnd, GW_OWNER) != IntPtr.Zero) return true;

            long ex = GetWindowLongPtr(hWnd, GWL_EXSTYLE).ToInt64();
            if ((ex & WS_EX_TOOLWINDOW) != 0 || (ex & WS_EX_NOACTIVATE) != 0) return true;

            // Skip cloaked windows (hidden UWP shells, other virtual desktops).
            if (DwmGetWindowAttribute(hWnd, DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0 && cloaked != 0)
                return true;

            int len = GetWindowTextLength(hWnd);
            if (len == 0) return true;
            var sb = new StringBuilder(len + 1);
            GetWindowText(hWnd, sb, sb.Capacity);
            string title = sb.ToString();

            GetWindowThreadProcessId(hWnd, out uint pid);
            if (pid == self) return true;

            string proc = "";
            try { proc = Process.GetProcessById((int)pid).ProcessName; } catch { }
            if (proc.Equals("Progman", StringComparison.OrdinalIgnoreCase)) return true;

            result.Add(new WindowInfo(hWnd, title, proc));
            return true;
        }, IntPtr.Zero);

        return result;
    }

    public static Screen[] GetScreens() =>
        Screen.AllScreens.OrderBy(s => s.Bounds.X).ThenBy(s => s.Bounds.Y).ToArray();

    public static Screen CurrentScreen(IntPtr hWnd) => Screen.FromHandle(hWnd);

    /// <summary>Moves a window to the target screen, keeping size/state (maximized stays maximized).</summary>
    public static bool MoveTo(IntPtr hWnd, Screen target)
    {
        var wp = new WINDOWPLACEMENT { length = System.Runtime.InteropServices.Marshal.SizeOf<WINDOWPLACEMENT>() };
        if (!GetWindowPlacement(hWnd, ref wp)) return false;

        // rcNormalPosition is in "workspace" coords (origin = primary work area top-left).
        var origin = Screen.PrimaryScreen!.WorkingArea.Location;
        var r = wp.rcNormalPosition;
        var normal = new Rectangle(r.Left + origin.X, r.Top + origin.Y, r.Right - r.Left, r.Bottom - r.Top);

        var src = Screen.FromRectangle(normal).WorkingArea;
        var dst = target.WorkingArea;

        int w = Math.Min(normal.Width, dst.Width);
        int h = Math.Min(normal.Height, dst.Height);
        int x = dst.X + Math.Clamp(normal.X - src.X, 0, Math.Max(0, dst.Width - w));
        int y = dst.Y + Math.Clamp(normal.Y - src.Y, 0, Math.Max(0, dst.Height - h));

        wp.rcNormalPosition = new RECT
        {
            Left = x - origin.X,
            Top = y - origin.Y,
            Right = x + w - origin.X,
            Bottom = y + h - origin.Y,
        };
        wp.flags = 0;
        return SetWindowPlacement(hWnd, ref wp);
    }
}
