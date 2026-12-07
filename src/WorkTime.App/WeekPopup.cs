using WorkTime.Core;

namespace WorkTime.App;

/// <summary>Borderless weekly summary shown above the tray. Hides when it loses focus.</summary>
internal sealed class WeekPopup : Form
{
    private static readonly TimeSpan ReopenGuard = TimeSpan.FromMilliseconds(300);

    // Chevrons from Segoe Fluent Icons, the Windows 11 system icon font.
    private static readonly string ChevronLeft = char.ConvertFromUtf32(0xE76B);
    private static readonly string ChevronRight = char.ConvertFromUtf32(0xE76C);
    private static readonly Font IconFont = new("Segoe Fluent Icons", 9);

    private readonly Func<DateOnly, DateTimeOffset, WeekSummary> _summarize;
    private readonly Label _header = new() { AutoSize = true, Anchor = AnchorStyles.None, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
    private readonly Label[] _dayNames = new Label[7];
    private readonly Label[] _dayTimes = new Label[7];
    private readonly Label _total = new() { AutoSize = true, Font = new Font("Segoe UI", 10, FontStyle.Bold) };

    private DateOnly _shownDay;
    private DateOnly _renderedToday;
    private DateTimeOffset _hiddenAt;

    public WeekPopup(Func<DateOnly, DateTimeOffset, WeekSummary> summarize)
    {
        _summarize = summarize;

        FormBorderStyle = FormBorderStyle.FixedToolWindow;
        ControlBox = false;
        Text = "";
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(12);
        Font = new Font("Segoe UI", 10);

        var previous = ArrowButton(ChevronLeft, "Previous week", () => ShiftWeek(-7));
        var next = ArrowButton(ChevronRight, "Next week", () => ShiftWeek(7));

        var header = new TableLayoutPanel { AutoSize = true, ColumnCount = 3, Dock = DockStyle.Top };
        header.Controls.Add(previous, 0, 0);
        header.Controls.Add(_header, 1, 0);
        header.Controls.Add(next, 2, 0);

        var rows = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Dock = DockStyle.Top };
        for (var i = 0; i < 7; i++)
        {
            _dayNames[i] = new Label { AutoSize = true, Margin = new Padding(3, 3, 24, 3) };
            _dayTimes[i] = new Label { AutoSize = true };
            rows.Controls.Add(_dayNames[i], 0, i);
            rows.Controls.Add(_dayTimes[i], 1, i);
        }
        rows.Controls.Add(new Label { Text = "Total", AutoSize = true, Font = _total.Font, Margin = new Padding(3, 9, 24, 3) }, 0, 7);
        _total.Margin = new Padding(3, 9, 3, 3);
        rows.Controls.Add(_total, 1, 7);

        var layout = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        layout.Controls.Add(header);
        layout.Controls.Add(rows);
        Controls.Add(layout);

        // Alt+F4 would close, and so dispose, the form; hide it instead so the tray can show it again.
        FormClosing += (_, e) =>
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
            }
        };

        KeyPreview = true;
        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape)
                Hide();
        };

        Deactivate += (_, _) =>
        {
            _hiddenAt = DateTimeOffset.Now;
            Hide();
        };
    }

    public void Toggle(DateTimeOffset now)
    {
        // Clicking the tray icon deactivates the popup first; don't reopen what that click just closed.
        if (Visible || now - _hiddenAt < ReopenGuard)
        {
            Hide();
            return;
        }

        _shownDay = Today(now);
        Render(now);
        Show();
        PlaceNextToTray();
        Activate();
    }

    public void Render(DateTimeOffset now)
    {
        var today = Today(now);

        // Left open across midnight: keep following today rather than staying on yesterday's week.
        if (_shownDay == _renderedToday)
            _shownDay = today;
        _renderedToday = today;

        var week = _summarize(_shownDay, now);

        _header.Text = $"Week {week.IsoWeek}, {week.IsoYear}";
        for (var i = 0; i < 7; i++)
        {
            var day = week.Days[i];
            _dayNames[i].Text = day.Date.ToString("ddd", System.Globalization.CultureInfo.CurrentCulture);
            _dayTimes[i].Text = (day.Active == TimeSpan.Zero ? "-" : Formatting.HoursMinutes(day.Active))
                + (day.Date == today ? "   (today, live)" : "");
        }
        _total.Text = Formatting.HoursMinutes(week.Total);
    }

    private static Button ArrowButton(string glyph, string tooltip, Action onClick)
    {
        var button = new Button
        {
            Text = glyph,
            Font = IconFont,
            Size = new Size(28, 28),
            Anchor = AnchorStyles.None,
            FlatStyle = FlatStyle.Flat,
            TabStop = false,
            Cursor = Cursors.Hand,
            AccessibleName = tooltip,
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = SystemColors.ControlLight;
        button.FlatAppearance.MouseDownBackColor = SystemColors.ControlDark;
        button.Click += (_, _) => onClick();
        new ToolTip().SetToolTip(button, tooltip);
        return button;
    }

    private void ShiftWeek(int days)
    {
        _shownDay = _shownDay.AddDays(days);
        Render(DateTimeOffset.Now);
    }

    private void PlaceNextToTray()
    {
        var cursor = Cursor.Position;
        Location = PopupPlacement.Place(Screen.FromPoint(cursor).WorkingArea, cursor, Size);
    }

    private static DateOnly Today(DateTimeOffset now) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, Oslo.Zone).DateTime);
}
