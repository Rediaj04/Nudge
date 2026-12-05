using System.Drawing;
using System.Windows.Forms;

namespace Nudge;

internal sealed partial class MainForm
{
    private Panel _macroPage = null!;
    private ListBox _macroEventsBox = null!;
    private Button _macroRecordBtn = null!;
    private Button _macroPauseBtn = null!;
    private Button _macroPlayBtn = null!;
    private Button _macroClearBtn = null!;
    private Label _macroCountLabel = null!;
    private Label _macroStatusLabel = null!;
    private CheckBox _macroLoopCheck = null!;
    private NumericUpDown _macroLoopCount = null!;
    private Label _macroTimesLabel = null!;
    private Label _macroSpeedLabel = null!;
    private SelectorButton _macroSpeed = null!;

    private void BuildMacroPage()
    {
        _macroPage = NewPage();

        var recording = NewCard(_macroPage, "macro.recordCard", 0, 0, 672, 120);
        recording.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _macroRecordBtn = NewButton(string.Empty, 16, 38, 150, 34);
        _macroClearBtn = NewButton(string.Empty, 180, 38, 150, 34);
        _macroPauseBtn = NewButton(string.Empty, 344, 38, 140, 34);
        _macroCountLabel = new Label
        {
            Text = string.Empty,
            Tag = "muted",
            Location = new Point(500, 47),
            AutoSize = true,
            ForeColor = Theme.Muted,
            Font = new Font("Segoe UI", 9f),
        };
        var hint = new Label
        {
            Text = string.Empty,
            Tag = "muted",
            Location = new Point(16, 84),
            AutoSize = true,
            ForeColor = Theme.Muted,
            Font = new Font("Segoe UI", 8.25f),
        };
        hint.Name = "macroHint";
        recording.Controls.AddRange(new Control[] { _macroRecordBtn, _macroClearBtn, _macroPauseBtn, _macroCountLabel, hint });

        var events = NewCard(_macroPage, "macro.eventsCard", 0, 130, 672, 240);
        events.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _macroEventsBox = new ListBox
        {
            Location = new Point(16, 32),
            Size = new Size(640, 192),
            BorderStyle = BorderStyle.FixedSingle,
            IntegralHeight = false,
            Font = new Font("Consolas", 8.75f),
            HorizontalScrollbar = true,
        };
        _macroEventsBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        events.Controls.Add(_macroEventsBox);

        var playback = NewCard(_macroPage, "macro.playCard", 0, 380, 672, 150);
        playback.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _macroPlayBtn = NewButton(string.Empty, 16, 38, 150, 34);
        _macroLoopCheck = new CheckBox
        {
            Text = string.Empty,
            Location = new Point(180, 44),
            AutoSize = true,
        };
        _macroLoopCount = NewNumber(300, 40, 90, 1, 99_999, 1);
        _macroLoopCount.Enabled = false;
        _macroTimesLabel = new Label
        {
            Text = string.Empty,
            Tag = "muted",
            Location = new Point(400, 46),
            AutoSize = true,
            ForeColor = Theme.Muted,
        };
        _macroSpeedLabel = new Label
        {
            Text = string.Empty,
            Tag = "muted",
            Location = new Point(470, 46),
            AutoSize = true,
            ForeColor = Theme.Muted,
        };
        _macroSpeed = new SelectorButton
        {
            Location = new Point(548, 40),
            Size = new Size(108, 28),
        };
        _macroSpeed.SetItems("0.5x", "1x", "1.5x", "2x");
        _macroSpeed.Select(1, false);

        _macroStatusLabel = new Label
        {
            Text = string.Empty,
            Tag = "muted",
            Location = new Point(16, 92),
            AutoSize = true,
            ForeColor = Theme.Muted,
            Font = new Font("Segoe UI", 8.75f),
        };

        playback.Controls.AddRange(new Control[]
        {
            _macroPlayBtn, _macroLoopCheck, _macroLoopCount, _macroTimesLabel,
            _macroSpeedLabel, _macroSpeed, _macroStatusLabel,
        });
    }

    private void WireMacroEvents()
    {
        _macroRecordBtn.Click += (_, _) => ToggleMacroRecording();
        _macroPlayBtn.Click += (_, _) => ToggleMacroPlayback();
        _macroClearBtn.Click += (_, _) => ClearMacro();
        _macroPauseBtn.Click += (_, _) => StopMacro();

        _macroLoopCheck.CheckedChanged += (_, _) =>
            _macroLoopCount.Enabled = _macroLoopCheck.Checked;

        _macro.EventsChanged += () =>
        {
            int count = _macro.Events.Count;
            Post(() => _macroCountLabel.Text = L.T("macro.eventsCount", count));
        };

        _macro.RecordingStopped += () => Post(() =>
        {
            UpdateMacroButtons();
            RefreshMacroList();
            SetStatus(L.T("macro.eventsCount", _macro.Events.Count));
        });

        _macro.PlaybackStopped += () => Post(() =>
        {
            UpdateMacroButtons();
            SetStatus(L.T("status.ready"));
        });

        _macro.Status += text => Post(() => _macroStatusLabel.Text = text);
    }

    private void ApplyMacroLanguage()
    {
        _macroRecordBtn.Text = _macro.IsRecording ? L.T("macro.stop") : L.T("macro.record");
        _macroPlayBtn.Text = _macro.IsPlaying ? L.T("macro.stopPlay") : L.T("macro.play");
        _macroClearBtn.Text = L.T("macro.clear");
        _macroPauseBtn.Text = L.T("macro.stop");
        _macroLoopCheck.Text = L.T("macro.loop");
        _macroTimesLabel.Text = L.T("macro.times");
        _macroSpeedLabel.Text = L.T("macro.speed");
        _macroCountLabel.Text = L.T("macro.eventsCount", _macro.Events.Count);

        int speedIndex = _macroSpeed.SelectedIndex;
        _macroSpeed.SetItems("0.5x", "1x", "1.5x", "2x");
        _macroSpeed.Select(Math.Clamp(speedIndex, 0, 3), false);

        var hint = _macroPage.Controls.Find("macroHint", true);
        if (hint.Length > 0 && hint[0] is Label label)
            label.Text = L.T("macro.hint");

        if (_macro.Events.Count == 0 && !_macro.IsRecording)
            _macroStatusLabel.Text = L.T("macro.empty");
    }

    private void ToggleMacro()
    {
        if (_macro.IsRecording)
        {
            _macro.StopRecording();
            return;
        }

        ToggleMacroPlayback();
    }

    private void ToggleMacroRecording()
    {
        if (_macro.IsPlaying) return;

        if (_macro.IsRecording)
        {
            _macro.StopRecording();
            return;
        }

        _macro.IgnoreVirtualKey = (uint)_hotkeyKey;
        _macro.IgnoreRect = RectangleToScreen(ClientRectangle);

        if (_macro.StartRecording())
        {
            _macroStatusLabel.Text = L.T("macro.recording");
            SetStatus(L.T("macro.recording"));
        }

        UpdateMacroButtons();
    }

    private void ToggleMacroPlayback()
    {
        if (_macro.IsRecording)
            _macro.StopRecording();

        if (_macro.IsPlaying)
        {
            _macro.StopPlayback();
            return;
        }

        if (_macro.Events.Count == 0)
        {
            _macroStatusLabel.Text = L.T("macro.empty");
            return;
        }

        int loops = _macroLoopCheck.Checked ? (int)_macroLoopCount.Value : 1;
        double speed = _macroSpeed.SelectedIndex switch
        {
            0 => 0.5,
            2 => 1.5,
            3 => 2.0,
            _ => 1.0,
        };

        _macro.Play(loops, speed);
        UpdateMacroButtons();
        SetStatus(L.T("macro.playing"));
    }

    private void ClearMacro()
    {
        if (_macro.IsRecording || _macro.IsPlaying) return;

        _macro.Events.Clear();
        RefreshMacroList();
    }

    private void StopMacro()
    {
        if (_macro.IsRecording)
        {
            _macro.StopRecording();
            return;
        }

        if (_macro.IsPlaying)
            _macro.StopPlayback();
    }

    private void UpdateMacroButtons()
    {
        _macroRecordBtn.Text = _macro.IsRecording ? L.T("macro.stop") : L.T("macro.record");
        _macroPlayBtn.Text = _macro.IsPlaying ? L.T("macro.stopPlay") : L.T("macro.play");
        _macroRecordBtn.Enabled = !_macro.IsPlaying;
        _macroPlayBtn.Enabled = !_macro.IsRecording;
        _macroClearBtn.Enabled = !_macro.IsRecording && !_macro.IsPlaying;
        _macroPauseBtn.Enabled = _macro.IsRecording || _macro.IsPlaying;
        UpdateRunningIndicator();
    }

    private void RefreshMacroList()
    {
        _macroEventsBox.BeginUpdate();
        _macroEventsBox.Items.Clear();

        for (int i = 0; i < _macro.Events.Count; i++)
            _macroEventsBox.Items.Add(Describe(_macro.Events[i]));

        _macroEventsBox.EndUpdate();

        if (_macroEventsBox.Items.Count > 0)
            _macroEventsBox.TopIndex = Math.Max(0, _macroEventsBox.Items.Count - 20);

        _macroCountLabel.Text = L.T("macro.eventsCount", _macro.Events.Count);

        if (_macro.Events.Count == 0 && !_macro.IsRecording && !_macro.IsPlaying)
            _macroStatusLabel.Text = L.T("macro.empty");

        UpdateMacroButtons();
    }

    private static string Describe(MacroEvent item)
    {
        string action = item.Kind switch
        {
            MacroEventKind.Move => $"Move ({item.X}, {item.Y})",
            MacroEventKind.MouseDown => $"Mouse {item.Button} down ({item.X}, {item.Y})",
            MacroEventKind.MouseUp => $"Mouse {item.Button} up ({item.X}, {item.Y})",
            MacroEventKind.Wheel => $"Wheel {item.Data} ({item.X}, {item.Y})",
            MacroEventKind.KeyDown => $"Key {KeyName(item.Data)} down",
            _ => $"Key {KeyName(item.Data)} up",
        };

        return $"{item.Delay,6} ms   {action}";
    }

    private static string KeyName(int virtualKey)
        => new KeysConverter().ConvertToString((Keys)virtualKey) ?? virtualKey.ToString();
}
