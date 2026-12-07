using System.Runtime.InteropServices;
using WorkTime.Core;

namespace WorkTime.App;

internal static partial class NativeIdle
{
    /// <summary>When the user last pressed a key or moved the mouse in this session.</summary>
    public static DateTimeOffset LastInput(DateTimeOffset now)
    {
        var info = new LastInputInfo { Size = (uint)Marshal.SizeOf<LastInputInfo>() };
        if (!GetLastInputInfo(ref info))
            return now;

        // GetTickCount, not Environment.TickCount: GetLastInputInfo is documented against GetTickCount, and
        // Environment.TickCount was measured on a different clock under .NET 11 (37 days apart on a 21-day uptime).
        return now - IdleTime.Elapsed(GetTickCount(), info.Time);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct LastInputInfo
    {
        public uint Size;
        public uint Time;
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetLastInputInfo(ref LastInputInfo info);

    [LibraryImport("kernel32.dll")]
    private static partial uint GetTickCount();
}
