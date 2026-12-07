using WorkTime.Core;

namespace WorkTime.App;

/// <summary>Edits the daily limit, idle timeout and pause end time. <see cref="Result"/> holds the new settings after OK.</summary>
internal sealed class SettingsForm : Form
{
    private readonly NumericUpDown _dailyLimitHours;
    private readonly NumericUpDown _idleMinutes;
    private readonly DateTimePicker _pauseEndsAt;

    public Settings Result { get; private set; }

    public SettingsForm(Settings current)
    {
        Result = current;

        Text = "WorkTime settings";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(12);
        Font = new Font("Segoe UI", 10);

        _dailyLimitHours = new NumericUpDown
        {
            Minimum = (decimal)Settings.MinDailyLimit.TotalHours,
            Maximum = (decimal)Settings.MaxDailyLimit.TotalHours,
            Increment = 0.25m,
            DecimalPlaces = 2,
            Value = (decimal)current.DailyLimit.TotalHours,
            Width = 80,
        };
        _idleMinutes = new NumericUpDown
        {
            Minimum = (decimal)Settings.MinIdleThreshold.TotalMinutes,
            Maximum = (decimal)Settings.MaxIdleThreshold.TotalMinutes,
            Value = (decimal)current.IdleThreshold.TotalMinutes,
            Width = 80,
        };

        _pauseEndsAt = new DateTimePicker
        {
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "HH:mm",
            ShowUpDown = true,
            Value = DateTime.Today + current.PauseEndsAt.ToTimeSpan(),
            Width = 80,
        };

        var fields = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Dock = DockStyle.Top };
        fields.Controls.Add(FieldLabel("Turn the icon red after (hours a day)"), 0, 0);
        fields.Controls.Add(_dailyLimitHours, 1, 0);
        fields.Controls.Add(FieldLabel("Count as away after no input for (minutes)"), 0, 1);
        fields.Controls.Add(_idleMinutes, 1, 1);
        fields.Controls.Add(FieldLabel("End a forgotten pause at"), 0, 2);
        fields.Controls.Add(_pauseEndsAt, 1, 2);

        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, AutoSize = true };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };
        ok.Click += (_, _) => Result = new Settings(
            TimeSpan.FromHours((double)_dailyLimitHours.Value),
            TimeSpan.FromMinutes((double)_idleMinutes.Value),
            TimeOnly.FromDateTime(_pauseEndsAt.Value)).Clamped();
        AcceptButton = ok;
        CancelButton = cancel;

        var buttons = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Top, Margin = new Padding(0, 12, 0, 0) };
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(ok);

        var layout = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        layout.Controls.Add(fields);
        layout.Controls.Add(buttons);
        Controls.Add(layout);
    }

    private static Label FieldLabel(string text) => new()
    {
        Text = text,
        AutoSize = true,
        Anchor = AnchorStyles.Left,
        Margin = new Padding(3, 6, 12, 6),
    };
}
