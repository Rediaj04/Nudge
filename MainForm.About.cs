using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace Nudge;

internal sealed partial class MainForm
{
    private Panel _aboutPage = null!;
    private Label _aboutDescription = null!;
    private Label _aboutVersion = null!;
    private Label _aboutCreated = null!;
    private Label _aboutThanks = null!;
    private Label _aboutContribute = null!;
    private Label _aboutLicense = null!;
    private LinkLabel _aboutRepo = null!;
    private LinkLabel _aboutIssues = null!;

    private void BuildAboutPage()
    {
        _aboutPage = NewPage();

        var about = NewCard(_aboutPage, "about.aboutCard", 0, 0, 672, 170);
        about.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

        _aboutDescription = new Label
        {
            Text = string.Empty,
            Location = new Point(16, 32),
            Size = new Size(550, 52),
            Font = new Font("Segoe UI", 9.5f),
        };

        _aboutVersion = new Label
        {
            Text = string.Empty,
            Tag = "muted",
            Location = new Point(16, 94),
            AutoSize = true,
            ForeColor = Theme.Muted,
            Font = new Font("Segoe UI", 9f),
        };

        _aboutLicense = new Label
        {
            Text = string.Empty,
            Tag = "muted",
            Location = new Point(16, 120),
            Size = new Size(640, 36),
            ForeColor = Theme.Muted,
            Font = new Font("Segoe UI", 8.75f),
        };

        about.Controls.AddRange(new Control[] { _aboutDescription, _aboutVersion, _aboutLicense });

        if (_brandImage is not null)
        {
            var logo = new PictureBox
            {
                Image = _brandImage,
                Location = new Point(584, 32),
                Size = new Size(72, 72),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
            };
            about.Controls.Add(logo);
        }

        var credits = NewCard(_aboutPage, "about.creditsCard", 0, 180, 672, 150);
        credits.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

        _aboutCreated = new Label
        {
            Text = string.Empty,
            Location = new Point(16, 32),
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
        };

        _aboutThanks = new Label
        {
            Text = string.Empty,
            Tag = "muted",
            Location = new Point(16, 62),
            Size = new Size(640, 70),
            ForeColor = Theme.Muted,
            Font = new Font("Segoe UI", 9f),
        };

        credits.Controls.AddRange(new Control[] { _aboutCreated, _aboutThanks });

        var contribute = NewCard(_aboutPage, "about.contributeCard", 0, 340, 672, 180);
        contribute.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

        _aboutContribute = new Label
        {
            Text = string.Empty,
            Location = new Point(16, 32),
            Size = new Size(640, 56),
            Font = new Font("Segoe UI", 9.5f),
        };

        _aboutRepo = NewLink(16, 100);
        _aboutRepo.LinkClicked += (_, _) => OpenUrl("https://github.com/Rediaj04/Nudge");

        _aboutIssues = NewLink(16, 132);
        _aboutIssues.LinkClicked += (_, _) => OpenUrl("https://github.com/Rediaj04/Nudge/issues");

        contribute.Controls.AddRange(new Control[] { _aboutContribute, _aboutRepo, _aboutIssues });
    }

    private static LinkLabel NewLink(int x, int y) => new()
    {
        Text = string.Empty,
        Location = new Point(x, y),
        AutoSize = true,
        Font = new Font("Segoe UI", 10f),
    };

    private void ApplyAboutLanguage()
    {
        _aboutDescription.Text = L.T("about.description");
        _aboutVersion.Text = L.T("about.version", VersionText);
        _aboutLicense.Text = L.T("about.license");
        _aboutCreated.Text = L.T("about.created", "Rediaj04");
        _aboutThanks.Text = L.T("about.thanks");
        _aboutContribute.Text = L.T("about.contribute");
        _aboutRepo.Text = L.T("about.repo");
        _aboutIssues.Text = L.T("about.issues");
    }

    private static void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch
        {
            // abrir el navegador nunca debe romper la app
        }
    }
}
