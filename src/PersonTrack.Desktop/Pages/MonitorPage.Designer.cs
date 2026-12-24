#nullable enable
using PersonTrack.Desktop.Controls;

namespace PersonTrack.Desktop.Pages;

partial class MonitorPage
{
    private System.ComponentModel.IContainer? components;
    private TableLayoutPanel layout = null!;
    private FlowLayoutPanel toolbar = null!;
    private Label cameraLabel = null!;
    private ComboBox cameraCombo = null!;
    private Label sourceLabel = null!;
    private TextBox sourceBox = null!;
    private Button openButton = null!;
    private Button connectButton = null!;
    private Button playButton = null!;
    private Button pauseButton = null!;
    private Button stopButton = null!;
    private Label speedLabel = null!;
    private ComboBox speedCombo = null!;
    private Button analyzeButton = null!;
    private Button stopAnalyzeButton = null!;
    private Button snapshotButton = null!;
    private Button demoButton = null!;
    private TableLayoutPanel body = null!;
    private TableLayoutPanel canvasArea = null!;
    private VideoCanvas canvas = null!;
    private TableLayoutPanel progressPanel = null!;
    private Label timeLabel = null!;
    private TrackBar progressBar = null!;
    private Label infoLabel = null!;
    private Panel statsPanel = null!;
    private Label statsTitle = null!;
    private Label statsBody = null!;
    private Label aiStatusLabel = null!;
    private Button correctButton = null!;
    private Panel eventsPanel = null!;
    private Label statusLabel = null!;
    private DataGridView eventsGrid = null!;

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
        cameraLabel = new Label();
        cameraCombo = new ComboBox();
        sourceLabel = new Label();
        sourceBox = new TextBox();
        openButton = new Button();
        connectButton = new Button();
        playButton = new Button();
        pauseButton = new Button();
        stopButton = new Button();
        speedLabel = new Label();
        speedCombo = new ComboBox();
        analyzeButton = new Button();
        stopAnalyzeButton = new Button();
        snapshotButton = new Button();
        demoButton = new Button();
        body = new TableLayoutPanel();
        canvasArea = new TableLayoutPanel();
        canvas = new VideoCanvas();
        progressPanel = new TableLayoutPanel();
        timeLabel = new Label();
        progressBar = new TrackBar();
        infoLabel = new Label();
        statsPanel = new Panel();
        statsTitle = new Label();
        statsBody = new Label();
        aiStatusLabel = new Label();
        correctButton = new Button();
        eventsPanel = new Panel();
        statusLabel = new Label();
        eventsGrid = new DataGridView();
        layout.SuspendLayout();
        toolbar.SuspendLayout();
        body.SuspendLayout();
        canvasArea.SuspendLayout();
        progressPanel.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)progressBar).BeginInit();
        statsPanel.SuspendLayout();
        eventsPanel.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)eventsGrid).BeginInit();
        SuspendLayout();

        layout.Dock = DockStyle.Fill;
        layout.ColumnCount = 1;
        layout.RowCount = 3;
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 86F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 186F));
        layout.Controls.Add(toolbar, 0, 0);
        layout.Controls.Add(body, 0, 1);
        layout.Controls.Add(eventsPanel, 0, 2);

        toolbar.Dock = DockStyle.Fill;
        toolbar.WrapContents = true;
        toolbar.Padding = new Padding(0, 2, 0, 0);
        cameraLabel.AutoSize = true;
        cameraLabel.Text = "摄像头";
        cameraLabel.Margin = new Padding(0, 9, 4, 0);
        cameraCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        cameraCombo.Width = 120;
        cameraCombo.Margin = new Padding(0, 5, 10, 4);
        sourceLabel.AutoSize = true;
        sourceLabel.Text = "视频来源";
        sourceLabel.Margin = new Padding(0, 9, 6, 0);
        sourceBox.Width = 360;
        sourceBox.Margin = new Padding(0, 6, 8, 4);
        speedLabel.AutoSize = true;
        speedLabel.Text = "倍速";
        speedLabel.Margin = new Padding(6, 9, 4, 0);
        speedCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        speedCombo.Width = 70;
        speedCombo.Items.AddRange(new object[] { "0.5x", "1x", "2x", "4x" });
        speedCombo.SelectedIndex = 1;
        speedCombo.Margin = new Padding(0, 5, 8, 4);

        Button[] all_buttons = { openButton, connectButton, playButton, pauseButton, stopButton, analyzeButton, stopAnalyzeButton, snapshotButton, demoButton };
        foreach (Button button in all_buttons)
        {
            button.AutoSize = true;
            button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            button.MinimumSize = new Size(82, 34);
            button.Padding = new Padding(9, 2, 9, 2);
            button.FlatStyle = FlatStyle.Flat;
            button.Cursor = Cursors.Hand;
            button.BackColor = Color.White;
            button.ForeColor = UiStyle.Text;
            button.Margin = new Padding(0, 4, 6, 4);
            button.UseVisualStyleBackColor = false;
            button.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        }
        analyzeButton.BackColor = UiStyle.Accent;
        analyzeButton.ForeColor = Color.White;
        analyzeButton.FlatAppearance.BorderColor = UiStyle.Accent;
        openButton.Text = "打开视频";
        connectButton.Text = "连接来源";
        playButton.Text = "播放";
        pauseButton.Text = "暂停";
        stopButton.Text = "停止";
        analyzeButton.Text = "开始分析";
        stopAnalyzeButton.Text = "停止分析";
        snapshotButton.Text = "截图";
        demoButton.Text = "演示数据";

        toolbar.Controls.Add(cameraLabel);
        toolbar.Controls.Add(cameraCombo);
        toolbar.Controls.Add(sourceLabel);
        toolbar.Controls.Add(sourceBox);
        toolbar.Controls.Add(openButton);
        toolbar.Controls.Add(connectButton);
        toolbar.Controls.Add(playButton);
        toolbar.Controls.Add(pauseButton);
        toolbar.Controls.Add(stopButton);
        toolbar.Controls.Add(speedLabel);
        toolbar.Controls.Add(speedCombo);
        toolbar.Controls.Add(analyzeButton);
        toolbar.Controls.Add(stopAnalyzeButton);
        toolbar.Controls.Add(snapshotButton);
        toolbar.Controls.Add(demoButton);

        body.Dock = DockStyle.Fill;
        body.ColumnCount = 2;
        body.RowCount = 1;
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 270F));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        body.Controls.Add(canvasArea, 0, 0);
        body.Controls.Add(statsPanel, 1, 0);

        canvasArea.Dock = DockStyle.Fill;
        canvasArea.ColumnCount = 1;
        canvasArea.RowCount = 2;
        canvasArea.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        canvasArea.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        canvasArea.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
        canvasArea.Controls.Add(canvas, 0, 0);
        canvasArea.Controls.Add(progressPanel, 0, 1);
        canvas.Dock = DockStyle.Fill;
        canvas.Margin = new Padding(0, 0, 0, 4);

        progressPanel.Dock = DockStyle.Fill;
        progressPanel.ColumnCount = 3;
        progressPanel.RowCount = 1;
        progressPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 148F));
        progressPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        progressPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 310F));
        progressPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        progressPanel.Controls.Add(timeLabel, 0, 0);
        progressPanel.Controls.Add(progressBar, 1, 0);
        progressPanel.Controls.Add(infoLabel, 2, 0);
        timeLabel.AutoSize = false;
        timeLabel.Dock = DockStyle.Fill;
        timeLabel.TextAlign = ContentAlignment.MiddleLeft;
        timeLabel.Text = "00:00:00 / 00:00:00";
        timeLabel.ForeColor = UiStyle.Text;
        progressBar.Dock = DockStyle.Fill;
        progressBar.Maximum = 100;
        progressBar.TickStyle = TickStyle.None;
        progressBar.AutoSize = false;
        progressBar.Height = 26;
        infoLabel.AutoSize = false;
        infoLabel.Dock = DockStyle.Fill;
        infoLabel.TextAlign = ContentAlignment.MiddleRight;
        infoLabel.ForeColor = Color.FromArgb(93, 111, 130);
        infoLabel.Text = "未载入视频";

        statsPanel.Dock = DockStyle.Fill;
        statsPanel.BackColor = Color.White;
        statsPanel.Padding = new Padding(14, 10, 12, 10);
        statsPanel.Margin = new Padding(12, 0, 0, 0);
        statsTitle.Dock = DockStyle.Top;
        statsTitle.Height = 30;
        statsTitle.Text = "实时人数统计";
        statsTitle.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);
        statsTitle.ForeColor = UiStyle.Text;
        statsBody.Dock = DockStyle.Fill;
        statsBody.Font = new Font("Microsoft YaHei UI", 10.5F);
        statsBody.ForeColor = UiStyle.Text;
        statsBody.Text = "当前画面人数：0";
        aiStatusLabel.Dock = DockStyle.Bottom;
        aiStatusLabel.Height = 42;
        aiStatusLabel.Text = "AI 服务：未运行";
        aiStatusLabel.ForeColor = Color.FromArgb(93, 111, 130);
        aiStatusLabel.TextAlign = ContentAlignment.MiddleLeft;
        correctButton.Dock = DockStyle.Bottom;
        correctButton.Height = 34;
        correctButton.Text = "人数校正";
        correctButton.FlatStyle = FlatStyle.Flat;
        correctButton.BackColor = Color.White;
        correctButton.ForeColor = UiStyle.Text;
        correctButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        statsPanel.Controls.Add(statsBody);
        statsPanel.Controls.Add(statsTitle);
        statsPanel.Controls.Add(aiStatusLabel);
        statsPanel.Controls.Add(correctButton);

        eventsPanel.Dock = DockStyle.Fill;
        eventsPanel.BackColor = Color.White;
        eventsPanel.Margin = new Padding(0, 8, 0, 0);
        eventsPanel.Padding = new Padding(10, 6, 10, 6);
        statusLabel.Dock = DockStyle.Top;
        statusLabel.Height = 26;
        statusLabel.Text = "实时进出记录";
        statusLabel.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        statusLabel.ForeColor = UiStyle.Text;
        eventsGrid.Dock = DockStyle.Fill;
        eventsGrid.AutoGenerateColumns = true;
        eventsGrid.ReadOnly = true;
        eventsGrid.AllowUserToAddRows = false;
        eventsGrid.RowHeadersVisible = false;
        eventsGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        eventsGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        eventsGrid.BackgroundColor = Color.White;
        eventsGrid.BorderStyle = BorderStyle.None;
        eventsGrid.EnableHeadersVisualStyles = false;
        eventsGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(228, 236, 243);
        eventsGrid.ColumnHeadersHeight = 32;
        eventsPanel.Controls.Add(eventsGrid);
        eventsPanel.Controls.Add(statusLabel);

        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Microsoft YaHei UI", 9.5F);
        Controls.Add(layout);
        layout.ResumeLayout(false);
        toolbar.ResumeLayout(false);
        body.ResumeLayout(false);
        canvasArea.ResumeLayout(false);
        progressPanel.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)progressBar).EndInit();
        statsPanel.ResumeLayout(false);
        eventsPanel.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)eventsGrid).EndInit();
        ResumeLayout(false);
    }

    #endregion
}

