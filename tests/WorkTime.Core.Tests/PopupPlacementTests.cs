using System.Drawing;

namespace WorkTime.Core.Tests;

public class PopupPlacementTests
{
    private static readonly Size Popup = new(200, 300);
    private const int Margin = PopupPlacement.Margin;

    [Fact]
    public void Bottom_taskbar_opens_above_the_tray_at_the_bottom_right()
    {
        var area = new Rectangle(0, 0, 1920, 1032);

        Assert.Equal(
            new Point(1920 - 200 - Margin, 1032 - 300 - Margin),
            PopupPlacement.Place(area, cursor: new Point(1850, 1060), Popup));
    }

    [Fact]
    public void Top_taskbar_opens_below_it()
    {
        var area = new Rectangle(0, 48, 1920, 1032);

        Assert.Equal(
            new Point(1920 - 200 - Margin, 48 + Margin),
            PopupPlacement.Place(area, cursor: new Point(1850, 20), Popup));
    }

    [Fact]
    public void Left_taskbar_opens_beside_it_near_the_cursor_height()
    {
        var area = new Rectangle(48, 0, 1872, 1080);

        Assert.Equal(
            new Point(48 + Margin, 1080 - 300 - Margin),
            PopupPlacement.Place(area, cursor: new Point(20, 1040), Popup));
    }

    [Fact]
    public void Popup_stays_inside_the_working_area()
    {
        var area = new Rectangle(0, 0, 1920, 1032);
        var place = PopupPlacement.Place(area, cursor: new Point(960, 1060), Popup);

        Assert.InRange(place.X, area.Left, area.Right - Popup.Width);
        Assert.InRange(place.Y, area.Top, area.Bottom - Popup.Height);
    }
}
