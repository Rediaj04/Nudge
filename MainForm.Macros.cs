using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Nudge;

internal sealed partial class MainForm
{
    private Panel _macroPage = null!;
    private ListBox _macroEventsBox = null!;
    private Button _macroRecordBtn = null!;
    private Button _macroRecordDelayBtn = null!;
    private Button _macroPauseBtn = null!;
    private Button _macroPlayBtn = null!;
    private Button _macroClearBtn = null!;
    private Button _macroImportBtn = null!;
    private Button _macroExportBtn = null!;
    private Label _macroCountLabel = null!;
    private Label _macroStatusLabel = null!;
    private CheckBox _macroLoopCheck = null!;
    private CheckBox _macroInfiniteCheck = null!;
    private NumericUpDown _macroLoopCount = null!;
    private Label _macroTimesLabel = null!;
    private Label _macroSpeedLabel = null!;
    private SelectorButton _macroSpeed = null!;
    private readonly System.Windows.Forms.Timer _macroCountdownTimer = new();
    private readonly System.Windows.Forms.Timer _macroUiTimer = new();
    private int _macroCountdown;
    private bool _macroCountdownActive;
    private DateTime _macroRecordingStarted;
    private MacroProgress? _macroLastProgress;

    private void BuildMacroPage()
    {
        _macroPage = NewPage();

        var recording = NewCard(_macroPage, "macro.recordCard", 0, 0, 672, 120);
        recording.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _macroRecordBtn = NewButton(string.Empty, 16, 38, 115, 34);
        _macroRecordDelayBtn = NewButton(string.Empty, 137, 38, 120, 34);
        _macroRecordDelayBtn.AutoEllipsis = true;
        _macroClearBtn = NewButton(string.Empty, 263, 38, 95, 34);
        _macroPauseBtn = NewButton(string.Empty, 364, 38, 105, 34);
        _macroCountLabel = new Label
        {
            Text = string.Empty,
            Tag = "muted",
            Location = new Point(480, 47),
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
        recording.Controls.AddRange(new Control[]
        {
            _macroRecordBtn, _macroRecordDelayBtn, _macroClearBtn, _macroPauseBtn, _macroCountLabel, hint,
        });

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
        _macroImportBtn = NewButton(string.Empty, 432, 4, 104, 24);
        _macroImportBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _macroExportBtn = NewButton(string.Empty, 544, 4, 112, 24);
        _macroExportBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        events.Controls.AddRange(new Control[] { _macroEventsBox, _macroImportBtn, _macroExportBtn });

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
        _macroInfiniteCheck = new CheckBox
        {
            Text = "∞",
            Location = new Point(396, 44),
            AutoSize = true,
            Enabled = false,
        };
        _macroTimesLabel = new Label
        {
            Text = string.Empty,
            Tag = "muted",
            Location = new Point(430, 46),
            AutoSize = true,
            ForeColor = Theme.Muted,
        };
        _macroSpeedLabel = new Label
        {
            Text = string.Empty,
            Tag = "muted",
            Location = new Point(490, 46),
            AutoSize = true,
            ForeColor = Theme.Muted,
        };
        _macroSpeed = new SelectorButton
        {
            Location = new Point(556, 40),
            Size = new Size(100, 28),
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
            _macroPlayBtn, _macroLoopCheck, _macroLoopCount, _macroInfiniteCheck, _macroTimesLabel,
            _macroSpeedLabel, _macroSpeed, _macroStatusLabel,
        });

        _macroCountdownTimer.Interval = 1000;
        _macroCountdownTimer.Tick += (_, _) => TickMacroCountdown();
        _macroUiTimer.Interval = 500;
        _macroUiTimer.Tick += (_, _) => UpdateMacroActivity();
    }

    private void WireMacroEvents()
    {
        _macroRecordBtn.Click += (_, _) => ToggleMacroRecording();
        _macroRecordDelayBtn.Click += (_, _) => StartMacroCountdown();
        _macroPlayBtn.Click += (_, _) => ToggleMacroPlayback();
        _macroClearBtn.Click += (_, _) => ClearMacro();
        _macroPauseBtn.Click += (_, _) => StopMacro();
        _macroImportBtn.Click += (_, _) => ImportMacro();
        _macroExportBtn.Click += (_, _) => ExportMacro();

        _macroLoopCheck.CheckedChanged += (_, _) =>
        {
            bool enabled = _macroLoopCheck.Checked;
            _macroInfiniteCheck.Enabled = enabled;
            _macroLoopCount.Enabled = enabled && !_macroInfiniteCheck.Checked;
        };

        _macroInfiniteCheck.CheckedChanged += (_, _) =>
            _macroLoopCount.Enabled = _macroLoopCheck.Checked && !_macroInfiniteCheck.Checked;

        _macro.Progress += progress => Post(() => OnMacroProgress(progress));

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

            if (!_macro.IsPlaying)
            {
                _macroUiTimer.Stop();
                _macroBadge.HideState();
            }
        });

        _macro.PlaybackStopped += () => Post(() =>
        {
            _macroLastProgress = null;
            _macroUiTimer.Stop();
            _macroBadge.HideState();
            UpdateMacroButtons();
            SetStatus(L.T("status.ready"));
        });

        _macro.Status += text => Post(() => _macroStatusLabel.Text = text);
    }

    private void ApplyMacroLanguage()
    {
        _macroRecordBtn.Text = L.T("macro.record");
        _macroRecordDelayBtn.Text = L.T("macro.record3s");
        _macroPlayBtn.Text = _macro.IsPlaying ? L.T("macro.stopPlay") : L.T("macro.play");
        _macroClearBtn.Text = L.T("macro.clear");
        _macroPauseBtn.Text = L.T("macro.stop");
        _macroImportBtn.Text = L.T("macro.import");
        _macroExportBtn.Text = L.T("macro.export");
        _macroLoopCheck.Text = L.T("macro.loop");
        _macroInfiniteCheck.Text = L.T("macro.infinite");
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

        UpdateMacroActivity();
    }

    private void ToggleMacro()
    {
        if (_macroCountdownActive)
        {
            CancelMacroCountdown();
            return;
        }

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

        StartMacroRecording();
    }

    private void StartMacroRecording()
    {
        if (_macro.IsPlaying || _macro.IsRecording) return;

        CancelMacroCountdown();

        _macro.IgnoreVirtualKey = (uint)_hotkeyKey;
        _macro.IgnoreRect = RectangleToScreen(ClientRectangle);

        if (_macro.StartRecording())
        {
            _macroRecordingStarted = DateTime.Now;
            _macroLastProgress = null;
            _macroUiTimer.Start();
            _macroStatusLabel.Text = L.T("macro.recording");
            SetStatus(L.T("macro.recording"));
            UpdateMacroActivity();
        }

        UpdateMacroButtons();
    }

    private void StartMacroCountdown()
    {
        if (_macro.IsRecording || _macro.IsPlaying || _macroCountdownActive) return;

        _macroCountdown = 3;
        _macroCountdownActive = true;
        _macroUiTimer.Start();
        _macroCountdownTimer.Start();
        _macroStatusLabel.Text = L.T("macro.countdown", _macroCountdown);
        SetStatus(L.T("macro.countdown", _macroCountdown));

        UpdateMacroActivity();
        UpdateMacroButtons();
    }

    private void TickMacroCountdown()
    {
        if (!_macroCountdownActive)
        {
            _macroCountdownTimer.Stop();
            return;
        }

        _macroCountdown--;

        if (_macroCountdown <= 0)
        {
            _macroCountdownTimer.Stop();
            _macroCountdownActive = false;
            StartMacroRecording();
            return;
        }

        _macroStatusLabel.Text = L.T("macro.countdown", _macroCountdown);
        SetStatus(L.T("macro.countdown", _macroCountdown));
        UpdateMacroActivity();
    }

    private void CancelMacroCountdown()
    {
        if (!_macroCountdownActive) return;

        _macroCountdownActive = false;
        _macroCountdownTimer.Stop();

        if (!_macro.IsRecording && !_macro.IsPlaying)
        {
            _macroUiTimer.Stop();
            _macroBadge.HideState();
        }

        UpdateMacroButtons();
    }

    private void ToggleMacroPlayback()
    {
        if (_macroCountdownActive)
        {
            CancelMacroCountdown();
            return;
        }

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

        int loops = !_macroLoopCheck.Checked
            ? 1
            : _macroInfiniteCheck.Checked
                ? 0
                : (int)_macroLoopCount.Value;

        double speed = _macroSpeed.SelectedIndex switch
        {
            0 => 0.5,
            2 => 1.5,
            3 => 2.0,
            _ => 1.0,
        };

        _macroLastProgress = null;
        _macro.Play(loops, speed);
        _macroUiTimer.Start();
        UpdateMacroButtons();
        SetStatus(L.T("macro.playing"));
    }

    private void OnMacroProgress(MacroProgress progress)
    {
        _macroLastProgress = progress;
        UpdateMacroActivity();
    }

    private void UpdateMacroActivity()
    {
        if (_macroBadge is null) return;

        if (_macroCountdownActive)
        {
            _macroBadge.ShowState(
                L.T("macro.countdown", _macroCountdown),
                Color.FromArgb(245, 158, 11));
            return;
        }

        if (_macro.IsRecording)
        {
            var elapsed = DateTime.Now - _macroRecordingStarted;
            _macroBadge.ShowState(
                $"{L.T("macro.recording")} · {L.T("macro.eventsCount", _macro.Events.Count)} · {FormatClock(elapsed)}",
                Color.FromArgb(239, 68, 68));
            return;
        }

        if (_macro.IsPlaying && _macroLastProgress is { } progress)
        {
            int percent = (int)Math.Round(progress.Progress * 100);
            string caption = progress.TotalLoops > 0
                ? $"{L.T("macro.playing")} · {L.T("macro.loopProgress", progress.Loop, progress.TotalLoops, percent)}"
                : $"{L.T("macro.playing")} · {L.T("macro.loopProgressInfinite", progress.Loop, percent)}";

            _macroBadge.ShowState(caption, Color.FromArgb(34, 197, 94), progress.Progress, pulse: false);
            _macroStatusLabel.Text = $"{caption} · {L.T("macro.remaining", FormatClock(progress.Remaining))}";
            return;
        }

        _macroBadge.HideState();
    }

    private static string FormatClock(TimeSpan value)
    {
        if (value < TimeSpan.Zero)
            value = TimeSpan.Zero;

        return value.TotalHours >= 1
            ? $"{(int)value.TotalHours}:{value.Minutes:00}:{value.Seconds:00}"
            : $"{value.Minutes:00}:{value.Seconds:00}";
    }

    private void ExportMacro()
    {
        if (_macro.Events.Count == 0)
        {
            _macroStatusLabel.Text = L.T("macro.exportEmpty");
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Title = L.T("macro.exportTitle"),
            Filter = L.T("macro.fileFilter"),
            DefaultExt = "nudge",
            AddExtension = true,
            FileName = "macro.nudge",
            OverwritePrompt = true,
        };

        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            var file = new MacroFile
            {
                Name = Path.GetFileNameWithoutExtension(dialog.FileName),
                Events = _macro.Events.ToList(),
            };

            MacroFile.Save(dialog.FileName, file);
            _macroStatusLabel.Text = L.T("macro.exported", file.Name);
            SetStatus(L.T("macro.exported", file.Name));
        }
        catch (Exception exception)
        {
            Log.Write("ExportMacro", exception);
            MessageBox.Show(
                this,
                L.T("macro.exportError"),
                L.T("macro.exportTitle"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void ImportMacro()
    {
        using var dialog = new OpenFileDialog
        {
            Title = L.T("macro.importTitle"),
            Filter = L.T("macro.fileFilter"),
            CheckFileExists = true,
            Multiselect = false,
        };

        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            var file = MacroFile.Load(dialog.FileName);

            if (_macro.Events.Count > 0)
            {
                var result = MessageBox.Show(
                    this,
                    L.T("macro.confirmReplace"),
                    L.T("macro.importTitle"),
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (result != DialogResult.Yes) return;
            }

            _macro.Events.Clear();
            _macro.Events.AddRange(file.Events);
            _macroLastProgress = null;
            RefreshMacroList();

            _macroStatusLabel.Text = L.T("macro.imported", file.Name);
            SetStatus(L.T("macro.imported", file.Name));
        }
        catch (Exception exception)
        {
            Log.Write("ImportMacro", exception);
            MessageBox.Show(
                this,
                L.T("macro.importError"),
                L.T("macro.importTitle"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void ClearMacro()
    {
        if (_macro.IsRecording || _macro.IsPlaying || _macroCountdownActive) return;

        _macro.Events.Clear();
        RefreshMacroList();
    }

    private void StopMacro()
    {
        CancelMacroCountdown();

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
        _macroRecordBtn.Text = L.T("macro.record");
        _macroRecordDelayBtn.Text = L.T("macro.record3s");
        _macroPlayBtn.Text = _macro.IsPlaying ? L.T("macro.stopPlay") : L.T("macro.play");
        _macroImportBtn.Text = L.T("macro.import");
        _macroExportBtn.Text = L.T("macro.export");

        bool idle = !_macro.IsRecording && !_macro.IsPlaying && !_macroCountdownActive;

        _macroRecordBtn.Enabled = idle;
        _macroRecordDelayBtn.Enabled = idle;
        _macroPlayBtn.Enabled = !_macro.IsRecording && !_macroCountdownActive;
        _macroClearBtn.Enabled = idle;
        _macroPauseBtn.Enabled = !idle;
        _macroImportBtn.Enabled = idle;
        _macroExportBtn.Enabled = idle && _macro.Events.Count > 0;
        _macroLoopCheck.Enabled = idle;
        _macroLoopCount.Enabled = idle && _macroLoopCheck.Checked && !_macroInfiniteCheck.Checked;
        _macroInfiniteCheck.Enabled = idle && _macroLoopCheck.Checked;
        _macroSpeed.Enabled = idle;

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
