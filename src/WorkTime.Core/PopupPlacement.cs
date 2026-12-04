using System.Drawing;

namespace WorkTime.Core;

/// <summary>
/// Places the popup centred on the cursor, pushed inside the working area. The tray icon sits at the
/// edge of the working area, so this lands next to the taskbar wherever it is docked.
/// </summary>
public static class PopupPlacement
{
    public const int Margin = 8;

    public static Point Place(Rectangle workingArea, Point cursor, Size popup) => new(
        Clamp(cursor.X - popup.Width / 2, workingArea.Left + Margin, workingArea.Right - popup.Width - Margin),
        Clamp(cursor.Y - popup.Height / 2, workingArea.Top + Margin, workingArea.Bottom - popup.Height - Margin));

    // Not Math.Clamp: it throws when the popup is wider than the working area (max < min).
    private static int Clamp(int value, int min, int max) => Math.Max(min, Math.Min(value, max));
}
