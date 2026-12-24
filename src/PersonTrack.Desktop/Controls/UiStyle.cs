namespace PersonTrack.Desktop.Controls;

/// <summary>统一基础配色与控件工厂，保持系统控件，方便后续在 Designer 中调整。</summary>
internal static class UiStyle
{
    public static readonly Color Background = Color.FromArgb(241, 245, 249);
    public static readonly Color Sidebar = Color.FromArgb(20, 32, 50);
    public static readonly Color Accent = Color.FromArgb(0, 123, 137);
    public static readonly Color Text = Color.FromArgb(31, 45, 61);

    public static Button Button(string text, EventHandler handler, bool primary = false)
    {
        Button button = new()
        {
            Text = text, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new Size(88, 34), Padding = new Padding(10, 3, 10, 3),
            FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand,
            BackColor = primary ? Accent : Color.White,
            ForeColor = primary ? Color.White : Text,
            Margin = new Padding(0, 0, 8, 4), UseVisualStyleBackColor = false
        };
        button.FlatAppearance.BorderColor = primary ? Accent : Color.FromArgb(206, 216, 226);
        button.Click += handler;
        return button;
    }

    public static Label TextLabel(string text, float size = 10, bool bold = false)
    {
        return new Label
        {
            Text = text, AutoSize = true, ForeColor = Text,
            Font = new Font("Microsoft YaHei UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
            Margin = new Padding(0, 0, 0, 10)
        };
    }

    public static DataGridView Grid()
    {
        DataGridView grid = new()
        {
            Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
            AllowUserToDeleteRows = false, AllowUserToResizeRows = false,
            RowHeadersVisible = false, AutoGenerateColumns = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White, BorderStyle = BorderStyle.None,
            EnableHeadersVisualStyles = false
        };
        grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(228, 236, 243);
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Text;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft YaHei UI", 9, FontStyle.Bold);
        grid.ColumnHeadersHeight = 38;
        grid.RowTemplate.Height = 32;
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(220, 240, 241);
        grid.DefaultCellStyle.SelectionForeColor = Text;
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
        return grid;
    }

    public static DataGridView AutoGrid()
    {
        DataGridView grid = Grid();
        grid.AutoGenerateColumns = true;
        return grid;
    }
}

