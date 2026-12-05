using System.Drawing;
using System.Windows.Forms;

namespace Nudge;

internal sealed partial class MainForm
{
    private Panel _profilesPage = null!;
    private ListBox _profilesBox = null!;
    private Label _profilesInfo = null!;
    private Button _profileSaveBtn = null!;
    private Button _profileLoadBtn = null!;
    private Button _profileDeleteBtn = null!;
    private Button _profileRenameBtn = null!;
    private string? _activeProfile;

    private void BuildProfilesPage()
    {
        _profilesPage = NewPage();

        var list = NewCard(_profilesPage, "profiles.listCard", 0, 0, 672, 400);
        list.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _profilesBox = new ListBox
        {
            Location = new Point(16, 32),
            Size = new Size(420, 352),
            BorderStyle = BorderStyle.FixedSingle,
            IntegralHeight = false,
            Font = new Font("Segoe UI", 10f),
        };
        _profilesBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _profileSaveBtn = NewButton(string.Empty, 456, 32, 200, 30);
        _profileSaveBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _profileLoadBtn = NewButton(string.Empty, 456, 70, 200, 30);
        _profileLoadBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _profileRenameBtn = NewButton(string.Empty, 456, 108, 200, 30);
        _profileRenameBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _profileDeleteBtn = NewButton(string.Empty, 456, 146, 200, 30);
        _profileDeleteBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        list.Controls.AddRange(new Control[]
        {
            _profilesBox, _profileSaveBtn, _profileLoadBtn, _profileRenameBtn, _profileDeleteBtn,
        });

        var info = NewCard(_profilesPage, "profiles.infoCard", 0, 410, 672, 110);
        info.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _profilesInfo = new Label
        {
            Text = string.Empty,
            Tag = "muted",
            Location = new Point(16, 32),
            Size = new Size(640, 62),
            ForeColor = Theme.Muted,
            Font = new Font("Segoe UI", 9f),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
        };
        info.Controls.Add(_profilesInfo);
    }

    private void WireProfileEvents()
    {
        _profileSaveBtn.Click += (_, _) => SaveProfile();
        _profileLoadBtn.Click += (_, _) => LoadSelectedProfile();
        _profileDeleteBtn.Click += (_, _) => DeleteSelectedProfile();
        _profileRenameBtn.Click += (_, _) => RenameSelectedProfile();
        _profilesBox.DoubleClick += (_, _) => LoadSelectedProfile();
    }

    private void ApplyProfilesLanguage()
    {
        _profileSaveBtn.Text = L.T("profiles.save");
        _profileLoadBtn.Text = L.T("profiles.load");
        _profileRenameBtn.Text = L.T("profiles.rename");
        _profileDeleteBtn.Text = L.T("profiles.delete");
        RefreshProfiles();
    }

    private void RefreshProfiles()
    {
        string? selected = _profilesBox.SelectedItem as string;

        _profilesBox.BeginUpdate();
        _profilesBox.Items.Clear();

        foreach (var profile in _profiles.Profiles)
            _profilesBox.Items.Add(profile.Name);

        _profilesBox.EndUpdate();

        if (selected is not null)
        {
            int index = _profilesBox.Items.IndexOf(selected);
            if (index >= 0)
                _profilesBox.SelectedIndex = index;
        }
        else if (_activeProfile is not null)
        {
            int index = _profilesBox.Items.IndexOf(_activeProfile);
            if (index >= 0)
                _profilesBox.SelectedIndex = index;
        }

        if (_activeProfile is null)
        {
            _profilesInfo.Text = L.T("profiles.empty");
            return;
        }

        var active = _profiles.Profiles.Find(p => p.Name == _activeProfile);
        _profilesInfo.Text = active is null
            ? L.T("profiles.empty")
            : $"{L.T("profiles.current", active.Name)}\r\n{L.T("profiles.summary", active.Click.Points.Count, active.Macro.Count)}";
    }

    private Profile? SelectedProfile()
    {
        if (_profilesBox.SelectedItem is not string name) return null;
        return _profiles.Profiles.Find(p => p.Name == name);
    }

    private void SaveProfile()
    {
        string initial = _activeProfile ?? $"Perfil {_profiles.Profiles.Count + 1}";
        string? name = Prompt.Text(this, L.T("profiles.save"), L.T("profiles.name"), initial);
        if (name is null) return;

        var profile = new Profile
        {
            Name = name,
            Click = CaptureClickSettings(),
            Macro = _macro.Events.ToList(),
            Color = CaptureColorSettings(),
        };

        int index = _profiles.Profiles.FindIndex(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
        if (index >= 0)
            _profiles.Profiles[index] = profile;
        else
            _profiles.Profiles.Add(profile);

        _profiles.Save();
        _activeProfile = name;
        RefreshProfiles();
        SetStatus(L.T("profiles.saved"));
    }

    private void LoadSelectedProfile()
    {
        var profile = SelectedProfile();
        if (profile is null) return;

        ApplyProfile(profile, true);
    }

    private void ApplyProfile(Profile profile, bool announce)
    {
        ApplyClickSettings(profile.Click);
        RefreshPoints();

        _macro.Events.Clear();
        _macro.Events.AddRange(profile.Macro);
        RefreshMacroList();

        ApplyColorSettings(profile.Color);
        UpdateColorUi();

        _activeProfile = profile.Name;
        RefreshProfiles();

        if (announce)
            SetStatus(L.T("profiles.loaded", profile.Name));
    }

    private void ApplyStartupProfile()
    {
        if (string.IsNullOrWhiteSpace(_settings.LastProfile)) return;

        var profile = _profiles.Profiles.Find(p => p.Name == _settings.LastProfile);
        if (profile is null) return;

        ApplyProfile(profile, false);
    }

    private void DeleteSelectedProfile()
    {
        var profile = SelectedProfile();
        if (profile is null) return;

        var result = MessageBox.Show(
            this,
            L.T("profiles.confirmDelete", profile.Name),
            L.T("profiles.delete"),
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (result != DialogResult.Yes) return;

        _profiles.Profiles.Remove(profile);
        _profiles.Save();

        if (_activeProfile == profile.Name)
            _activeProfile = null;

        RefreshProfiles();
    }

    private void RenameSelectedProfile()
    {
        var profile = SelectedProfile();
        if (profile is null) return;

        string? name = Prompt.Text(this, L.T("profiles.rename"), L.T("profiles.name"), profile.Name);
        if (name is null) return;

        if (_activeProfile == profile.Name)
            _activeProfile = name;

        profile.Name = name;
        _profiles.Save();
        RefreshProfiles();
    }
}
