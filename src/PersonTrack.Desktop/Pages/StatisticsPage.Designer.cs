#nullable enable
using PersonTrack.Desktop.Controls;

namespace PersonTrack.Desktop.Pages;

partial class StatisticsPage
{
    private System.ComponentModel.IContainer? components;
    private TableLayoutPanel layout = null!;
    private FlowLayoutPanel toolbar = null!;
    private Label titleLabel = null!;
    private DateTimePicker datePicker = null!;
    private Button queryButton = null!;
    private Button exportButton = null!;
    private Label summaryLabel = null!;
    private TabControl tabs = null!;
    private TabPage hourlyTab = null!;
    private TabPage areaTab = null!;
    private TabPage flowTab = null!;
    private DataGridView hourlyGrid = null!;
    private DataGridView areaGrid = null!;
    private DataGridView flowGrid = null!;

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
        queryButton = new Button();
        exportButton = new Button();
        summaryLabel = new Label();
        tabs = new TabControl();
        hourlyTab = new TabPage();
        areaTab = new TabPage();
        flowTab = new TabPage();
        hourlyGrid = new DataGridView();
        areaGrid = new DataGridView();
        flowGrid = new DataGridView();
        layout.SuspendLayout();
        toolbar.SuspendLayout();
        tabs.SuspendLayout();
        hourlyTab.SuspendLayout();
        areaTab.SuspendLayout();
        flowTab.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)hourlyGrid).BeginInit();
        ((System.ComponentModel.ISupportInitialize)areaGrid).BeginInit();
        ((System.ComponentModel.ISupportInitialize)flowGrid).BeginInit();
        SuspendLayout();

        layout.Dock = DockStyle.Fill;
        layout.ColumnCount = 1;
        layout.RowCount = 4;
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.Controls.Add(toolbar, 0, 0);
        layout.Controls.Add(summaryLabel, 0, 1);
        layout.Controls.Add(tabs, 0, 3);

        toolbar.Dock = DockStyle.Fill;
        titleLabel.AutoSize = true;
        titleLabel.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold);
        titleLabel.ForeColor = UiStyle.Text;
        titleLabel.Margin = new Padding(0, 7, 16, 0);
        titleLabel.Text = "数据统计";
        datePicker.Format = DateTimePickerFormat.Short;
        datePicker.Width = 130;
        datePicker.Margin = new Padding(0, 5, 8, 0);
        foreach (Button button in new[] { queryButton, exportButton })
        {
            button.AutoSize = true;
            button.MinimumSize = new Size(80, 30);
            button.FlatStyle = FlatStyle.Flat;
            button.BackColor = Color.White;
            button.ForeColor = UiStyle.Text;
            button.Margin = new Padding(0, 3, 6, 3);
            button.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        }
        queryButton.Text = "查询";
        exportButton.Text = "导出 Excel";
        toolbar.Controls.Add(titleLabel);
        toolbar.Controls.Add(datePicker);
        toolbar.Controls.Add(queryButton);
        toolbar.Controls.Add(exportButton);
        summaryLabel.Dock = DockStyle.Fill;
        summaryLabel.Font = new Font("Microsoft YaHei UI", 14F, FontStyle.Bold);
        summaryLabel.ForeColor = UiStyle.Accent;
        summaryLabel.TextAlign = ContentAlignment.MiddleLeft;
        summaryLabel.Text = "进入人次 0    离开人次 0    净进入量 0    异常记录 0";
        tabs.Dock = DockStyle.Fill;
        tabs.Controls.Add(hourlyTab);
        tabs.Controls.Add(areaTab);
        tabs.Controls.Add(flowTab);
        hourlyTab.Text = "每小时进出统计";
        areaTab.Text = "各区域统计";
        flowTab.Text = "区域流向统计";
        foreach (DataGridView grid in new[] { hourlyGrid, areaGrid, flowGrid })
        {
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
            grid.ColumnHeadersHeight = 32;
        }
        hourlyTab.Controls.Add(hourlyGrid);
        areaTab.Controls.Add(areaGrid);
        flowTab.Controls.Add(flowGrid);

        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Microsoft YaHei UI", 9.5F);
        Controls.Add(layout);
        layout.ResumeLayout(false);
        toolbar.ResumeLayout(false);
        tabs.ResumeLayout(false);
        hourlyTab.ResumeLayout(false);
        areaTab.ResumeLayout(false);
        flowTab.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)hourlyGrid).EndInit();
        ((System.ComponentModel.ISupportInitialize)areaGrid).EndInit();
        ((System.ComponentModel.ISupportInitialize)flowGrid).EndInit();
        ResumeLayout(false);
    }

    #endregion
}

