#nullable enable
using PersonTrack.Desktop.Controls;

namespace PersonTrack.Desktop.Pages;

partial class HistoryPage
{
    private System.ComponentModel.IContainer? components;
    private TableLayoutPanel layout = null!;
    private FlowLayoutPanel toolbar = null!;
    private Label titleLabel = null!;
    private DateTimePicker datePicker = null!;
    private Button refreshButton = null!;
    private Button exportButton = null!;
    private Label infoLabel = null!;
    private DataGridView grid = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing) components?.Dispose();
        base.Dispose(disposing);
    }

    #region Component Designer generated code

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        layout = new TableLayoutPanel();
        toolbar = new FlowLayoutPanel();
        titleLabel = new Label();
        datePicker = new DateTimePicker();
        refreshButton = new Button();
        exportButton = new Button();
        infoLabel = new Label();
        grid = new DataGridView();
        layout.SuspendLayout();
        toolbar.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        SuspendLayout();

        layout.Dock = DockStyle.Fill;
        layout.ColumnCount = 1;
        layout.RowCount = 3;
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.Controls.Add(toolbar, 0, 0);
        layout.Controls.Add(infoLabel, 0, 1);
        layout.Controls.Add(grid, 0, 2);
        toolbar.Dock = DockStyle.Fill;
        titleLabel.AutoSize = true;
        titleLabel.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold);
        titleLabel.ForeColor = UiStyle.Text;
        titleLabel.Margin = new Padding(0, 7, 16, 0);
        titleLabel.Text = "进出记录";
        datePicker.Format = DateTimePickerFormat.Short;
        datePicker.Width = 130;
        datePicker.Margin = new Padding(0, 5, 8, 0);
        foreach (Button button in new[] { refreshButton, exportButton })
        {
            button.AutoSize = true;
            button.MinimumSize = new Size(80, 30);
            button.FlatStyle = FlatStyle.Flat;
            button.BackColor = Color.White;
            button.ForeColor = UiStyle.Text;
            button.Margin = new Padding(0, 3, 6, 3);
            button.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        }
        refreshButton.Text = "刷新";
        exportButton.Text = "导出当日 Excel";
        toolbar.Controls.Add(titleLabel);
        toolbar.Controls.Add(datePicker);
        toolbar.Controls.Add(refreshButton);
        toolbar.Controls.Add(exportButton);
        infoLabel.Dock = DockStyle.Fill;
        infoLabel.TextAlign = ContentAlignment.MiddleLeft;
        infoLabel.ForeColor = Color.FromArgb(93, 111, 130);
        infoLabel.Text = "就绪";
        grid.Dock = DockStyle.Fill;
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.RowHeadersVisible = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.BackgroundColor = Color.White;
        grid.BorderStyle = BorderStyle.None;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(228, 236, 243);
        grid.ColumnHeadersHeight = 34;

        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Microsoft YaHei UI", 9.5F);
        Controls.Add(layout);
        layout.ResumeLayout(false);
        toolbar.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        ResumeLayout(false);
    }

    #endregion
}

