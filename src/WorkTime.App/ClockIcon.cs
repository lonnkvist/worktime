using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace WorkTime.App;

/// <summary>A clock face drawn at the tray's icon size: white face with a dark rim, so it reads on light and dark taskbars.</summary>
internal static partial class ClockIcon
{
    public static Icon Create()
    {
        var size = SystemInformation.SmallIconSize.Width;
        using var bitmap = new Bitmap(size, size);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var rim = Math.Max(1f, size / 12f);
            var face = new RectangleF(rim / 2, rim / 2, size - rim - 1, size - rim - 1);
            using var rimPen = new Pen(Color.FromArgb(32, 32, 32), rim);
            g.FillEllipse(Brushes.White, face);
            g.DrawEllipse(rimPen, face);

            var centre = new PointF(size / 2f, size / 2f);
            using var hands = new Pen(Color.FromArgb(32, 32, 32), rim) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLine(hands, centre, new PointF(centre.X, size * 0.22f));
            g.DrawLine(hands, centre, new PointF(size * 0.72f, centre.Y));
        }

        var handle = bitmap.GetHicon();
        try
        {
            return (Icon)Icon.FromHandle(handle).Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DestroyIcon(IntPtr handle);
}
