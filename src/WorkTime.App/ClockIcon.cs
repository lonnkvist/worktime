using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace WorkTime.App;

/// <summary>
/// The clock face used for the tray and, through tools/MakeIcon.cs, for the exe. A dark rim keeps it readable
/// on light and dark taskbars. Over the daily limit the face turns red with white hands; while paused it is green.
/// </summary>
public static partial class ClockIcon
{
    private static readonly Color Ink = Color.FromArgb(32, 32, 32);
    private static readonly Color Red = Color.FromArgb(211, 47, 47);
    private static readonly Color Green = Color.FromArgb(56, 142, 60);

    /// <summary>A tray icon at the current small-icon size.</summary>
    public static Icon Create(ClockStyle style)
    {
        using var bitmap = Draw(SystemInformation.SmallIconSize.Width, style);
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

    public static Bitmap Draw(int size, ClockStyle style)
    {
        var bitmap = new Bitmap(size, size);
        using var g = Graphics.FromImage(bitmap);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var stroke = Math.Max(1f, size / 12f);
        var face = new RectangleF(stroke / 2, stroke / 2, size - stroke - 1, size - stroke - 1);
        var (faceColor, handColor) = style switch
        {
            ClockStyle.OverLimit => (Red, Color.White),
            ClockStyle.Paused => (Green, Color.White),
            _ => (Color.White, Ink),
        };
        using var faceBrush = new SolidBrush(faceColor);
        using var rimPen = new Pen(Ink, stroke);
        g.FillEllipse(faceBrush, face);
        g.DrawEllipse(rimPen, face);

        var centre = new PointF(size / 2f, size / 2f);
        using var hands = new Pen(handColor, stroke) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawLine(hands, centre, new PointF(centre.X, size * 0.22f));
        g.DrawLine(hands, centre, new PointF(size * 0.72f, centre.Y));

        return bitmap;
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DestroyIcon(IntPtr handle);
}

public enum ClockStyle
{
    Normal,
    OverLimit,
    Paused,
}
