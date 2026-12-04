using System.Drawing;
using System.Windows.Forms;

namespace Nudge;

/// <summary>Botón desplegable con menú temático (sustituye a ComboBox en modo oscuro).</summary>
internal sealed class SelectorButton : Button
{
    private string[] _items = Array.Empty<string>();

    public ContextMenuStrip Menu { get; } = new();
    public int SelectedIndex { get; private set; }
    public event EventHandler? SelectionChanged;

    public SelectorButton()
    {
        FlatStyle = FlatStyle.Flat;
        TextAlign = ContentAlignment.MiddleLeft;
        Font = new Font("Segoe UI", 10f);
        Cursor = Cursors.Hand;
        AutoEllipsis = true;

        Menu.ShowImageMargin = false;
        Menu.ShowCheckMargin = true;
        Menu.Padding = new Padding(1);

        Click += (_, _) =>
        {
            if (Menu.Items.Count > 0)
                Menu.Show(this, new Point(0, Height + 2));
        };
    }

    public void SetItems(params string[] items)
    {
        _items = items;
        Menu.Items.Clear();

        for (int i = 0; i < items.Length; i++)
        {
            int index = i;
            var item = new ToolStripMenuItem(items[i])
            {
                ForeColor = Theme.Text,
                BackColor = Theme.Card,
            };
            item.Click += (_, _) => Select(index);
            Menu.Items.Add(item);
        }

        if (SelectedIndex >= _items.Length)
            SelectedIndex = Math.Max(0, _items.Length - 1);

        UpdateText();
    }

    public void Select(int index, bool raise = true)
    {
        if (index < 0 || index >= _items.Length) return;

        bool changed = index != SelectedIndex;
        SelectedIndex = index;

        for (int i = 0; i < Menu.Items.Count; i++)
            if (Menu.Items[i] is ToolStripMenuItem item)
                item.Checked = i == index;

        UpdateText();

        if (changed && raise)
            SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private void UpdateText()
        => Text = _items.Length == 0 ? string.Empty : _items[SelectedIndex] + "   ▾";
}

internal sealed class ThemedColorTable : ProfessionalColorTable
{
    public override Color ToolStripDropDownBackground => Theme.Card;
    public override Color ImageMarginGradientBegin => Theme.Card;
    public override Color ImageMarginGradientMiddle => Theme.Card;
    public override Color ImageMarginGradientEnd => Theme.Card;
    public override Color MenuBorder => Theme.Border;
    public override Color MenuItemBorder => Theme.Border;
    public override Color MenuItemSelected => Theme.Hover;
    public override Color MenuItemSelectedGradientBegin => Theme.Hover;
    public override Color MenuItemSelectedGradientEnd => Theme.Hover;
    public override Color MenuItemPressedGradientBegin => Theme.Hover;
    public override Color MenuItemPressedGradientEnd => Theme.Hover;
    public override Color CheckBackground => Theme.Card;
    public override Color CheckSelectedBackground => Theme.Hover;
    public override Color CheckPressedBackground => Theme.Hover;
    public override Color SeparatorDark => Theme.Border;
    public override Color SeparatorLight => Theme.Border;
}
