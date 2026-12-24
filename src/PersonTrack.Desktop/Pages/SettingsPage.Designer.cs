#nullable enable
using PersonTrack.Desktop.Controls;

namespace PersonTrack.Desktop.Pages;

partial class SettingsPage
{
    private System.ComponentModel.IContainer? components;
    private TableLayoutPanel layout = null!;
    private Label titleLabel = null!;
    private Panel scrollPanel = null!;
    private TableLayoutPanel settingsTable = null!;
    private NumericUpDown confidenceBox = null!;
    private NumericUpDown analysisFpsBox = null!;
    private NumericUpDown trailLengthBox = null!;
    private NumericUpDown debounceBox = null!;
    private NumericUpDown resetBox = null!;
    private NumericUpDown areaConfirmBox = null!;
    private NumericUpDown crossingTimeoutBox = null!;
    private NumericUpDown trackLostBox = null!;
    private NumericUpDown trajectoryIntervalBox = null!;
    private NumericUpDown connectTimeoutBox = null!;
    private NumericUpDown reconnectBox = null!;
    private TextBox aiUrlBox = null!;
    private FlowLayoutPanel buttons = null!;
    private Button saveButton = null!;
    private Button reloadButton = null!;
    private Button defaultsButton = null!;
    private Label infoLabel = null!;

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
        titleLabel = new Label();
        scrollPanel = new Panel();
        settingsTable = new TableLayoutPanel();
        confidenceBox = new NumericUpDown();
        analysisFpsBox = new NumericUpDown();
        trailLengthBox = new NumericUpDown();
        debounceBox = new NumericUpDown();
        resetBox = new NumericUpDown();
        areaConfirmBox = new NumericUpDown();
        crossingTimeoutBox = new NumericUpDown();
        trackLostBox = new NumericUpDown();
        trajectoryIntervalBox = new NumericUpDown();
        connectTimeoutBox = new NumericUpDown();
        reconnectBox = new NumericUpDown();
        aiUrlBox = new TextBox();
        buttons = new FlowLayoutPanel();
        saveButton = new Button();
        reloadButton = new Button();
        defaultsButton = new Button();
        infoLabel = new Label();
        layout.SuspendLayout();
        scrollPanel.SuspendLayout();
        settingsTable.SuspendLayout();
        foreach (NumericUpDown box in new[] { confidenceBox, analysisFpsBox, trailLengthBox, debounceBox, resetBox, areaConfirmBox, crossingTimeoutBox, trackLostBox, trajectoryIntervalBox, connectTimeoutBox, reconnectBox })
            ((System.ComponentModel.ISupportInitialize)box).BeginInit();
        buttons.SuspendLayout();
        SuspendLayout();

        layout.Dock = DockStyle.Fill;
        layout.ColumnCount = 1;
        layout.RowCount = 4;
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
        layout.Controls.Add(titleLabel, 0, 0);
        layout.Controls.Add(scrollPanel, 0, 1);
        layout.Controls.Add(buttons, 0, 2);
        layout.Controls.Add(infoLabel, 0, 3);
        titleLabel.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold);
        titleLabel.ForeColor = UiStyle.Text;
        titleLabel.Text = "系统设置";
        titleLabel.TextAlign = ContentAlignment.MiddleLeft;
        scrollPanel.Dock = DockStyle.Fill;
        scrollPanel.AutoScroll = true;
        scrollPanel.BackColor = Color.White;
        settingsTable.Dock = DockStyle.Top;
        settingsTable.AutoSize = true;
        settingsTable.ColumnCount = 2;
        settingsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260F));
        settingsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        settingsTable.Padding = new Padding(16, 10, 16, 10);
        scrollPanel.Controls.Add(settingsTable);

        string[] labels =
        {
            "人员检测置信度（0~1）", "分析帧率（FPS）", "轨迹显示长度（点）", "位置防抖距离（px）",
            "边界重置距离（px）", "区域确认时间（ms）", "双线穿越超时（ms）", "追踪丢失容忍（ms）",
            "轨迹保存间隔（ms）", "视频连接超时（ms）", "重连初始间隔（ms）", "AI 服务地址"
        };
        Control[] inputs =
        {
            confidenceBox, analysisFpsBox, trailLengthBox, debounceBox, resetBox, areaConfirmBox,
            crossingTimeoutBox, trackLostBox, trajectoryIntervalBox, connectTimeoutBox, reconnectBox, aiUrlBox
        };
        for (int index = 0; index < labels.Length; index++)
        {
            settingsTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            settingsTable.Controls.Add(new Label { Text = labels[index], AutoSize = true, Anchor = AnchorStyles.Left }, 0, index);
            inputs[index].Anchor = AnchorStyles.Left | AnchorStyles.Right;
            settingsTable.Controls.Add(inputs[index], 1, index);
        }
        confidenceBox.DecimalPlaces = 2;
        confidenceBox.Minimum = 0;
        confidenceBox.Maximum = 1;
        confidenceBox.Increment = 0.05M;
        analysisFpsBox.DecimalPlaces = 1;
        analysisFpsBox.Minimum = 1;
        analysisFpsBox.Maximum = 120;
        analysisFpsBox.Increment = 1;
        trailLengthBox.Minimum = 1;
        trailLengthBox.Maximum = 2000;
        trailLengthBox.Increment = 5;
        debounceBox.DecimalPlaces = 1;
        debounceBox.Minimum = 1;
        debounceBox.Maximum = 200;
        resetBox.DecimalPlaces = 1;
        resetBox.Minimum = 1;
        resetBox.Maximum = 500;
        areaConfirmBox.Minimum = 0;
        areaConfirmBox.Maximum = 60000;
        areaConfirmBox.Increment = 50;
        crossingTimeoutBox.Minimum = 100;
        crossingTimeoutBox.Maximum = 60000;
        crossingTimeoutBox.Increment = 500;
        trackLostBox.Minimum = 100;
        trackLostBox.Maximum = 60000;
        trackLostBox.Increment = 100;
        trajectoryIntervalBox.Minimum = 0;
        trajectoryIntervalBox.Maximum = 60000;
        trajectoryIntervalBox.Increment = 50;
        connectTimeoutBox.Minimum = 500;
        connectTimeoutBox.Maximum = 60000;
        connectTimeoutBox.Increment = 500;
        reconnectBox.Minimum = 500;
        reconnectBox.Maximum = 60000;
        reconnectBox.Increment = 500;

        buttons.Dock = DockStyle.Fill;
        buttons.Padding = new Padding(0, 4, 0, 0);
        foreach (Button button in new[] { saveButton, reloadButton, defaultsButton })
        {
            button.AutoSize = true;
            button.MinimumSize = new Size(96, 32);
            button.FlatStyle = FlatStyle.Flat;
            button.BackColor = Color.White;
            button.ForeColor = UiStyle.Text;
            button.Margin = new Padding(0, 0, 8, 0);
            button.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
            buttons.Controls.Add(button);
        }
        saveButton.Text = "保存设置";
        saveButton.BackColor = UiStyle.Accent;
        saveButton.ForeColor = Color.White;
        reloadButton.Text = "重新载入";
        defaultsButton.Text = "恢复默认值";
        infoLabel.Dock = DockStyle.Fill;
        infoLabel.ForeColor = Color.FromArgb(93, 111, 130);
        infoLabel.Text = "参数保存到数据目录 settings.json，修改后需要重新开始分析才生效。";

        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Microsoft YaHei UI", 9.5F);
        Controls.Add(layout);
        layout.ResumeLayout(false);
        scrollPanel.ResumeLayout(false);
        settingsTable.ResumeLayout(false);
        settingsTable.PerformLayout();
        foreach (NumericUpDown box in new[] { confidenceBox, analysisFpsBox, trailLengthBox, debounceBox, resetBox, areaConfirmBox, crossingTimeoutBox, trackLostBox, trajectoryIntervalBox, connectTimeoutBox, reconnectBox })
            ((System.ComponentModel.ISupportInitialize)box).EndInit();
        buttons.ResumeLayout(false);
        ResumeLayout(false);
    }

    #endregion
}

