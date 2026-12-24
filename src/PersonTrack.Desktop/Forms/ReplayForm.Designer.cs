#nullable enable
using PersonTrack.Desktop.Controls;

namespace PersonTrack.Desktop.Forms;

partial class ReplayForm
{
    private System.ComponentModel.IContainer? components;
    private TableLayoutPanel layout = null!;
    private Label infoLabel = null!;
    private VideoCanvas canvas = null!;
    private TableLayoutPanel controlPanel = null!;
    private Button playPauseButton = null!;
    private Button backToEventButton = null!;
    private TrackBar seekBar = null!;
    private Label timeLabel = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            playTimer.Stop();
            playTimer.Dispose();
            capture?.Dispose();
            currentBitmap?.Dispose();
            components?.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Component Designer generated code

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        layout = new TableLayoutPanel();
        infoLabel = new Label();
        canvas = new VideoCanvas();
        controlPanel = new TableLayoutPanel();
        playPauseButton = new Button();
        backToEventButton = new Button();
        seekBar = new TrackBar();
        timeLabel = new Label();
        layout.SuspendLayout();
        controlPanel.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)seekBar).BeginInit();
        SuspendLayout();

        layout.Dock = DockStyle.Fill;
        layout.ColumnCount = 1;
        layout.RowCount = 3;
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
        layout.Controls.Add(infoLabel, 0, 0);
        layout.Controls.Add(canvas, 0, 1);
        layout.Controls.Add(controlPanel, 0, 2);

        infoLabel.Dock = DockStyle.Fill;
        infoLabel.BackColor = Color.White;
        infoLabel.Padding = new Padding(14, 6, 14, 4);
        infoLabel.ForeColor = UiStyle.Text;
        infoLabel.Font = new Font("Microsoft YaHei UI", 9.5F);
        infoLabel.Text = "录像回放";
        canvas.Dock = DockStyle.Fill;
        canvas.Margin = new Padding(0, 4, 0, 4);

        controlPanel.Dock = DockStyle.Fill;
        controlPanel.ColumnCount = 4;
        controlPanel.RowCount = 1;
        controlPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96F));
        controlPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110F));
        controlPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        controlPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 190F));
        controlPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        controlPanel.Controls.Add(playPauseButton, 0, 0);
        controlPanel.Controls.Add(backToEventButton, 1, 0);
        controlPanel.Controls.Add(seekBar, 2, 0);
        controlPanel.Controls.Add(timeLabel, 3, 0);
        foreach (Button button in new[] { playPauseButton, backToEventButton })
        {
            button.Dock = DockStyle.Fill;
            button.FlatStyle = FlatStyle.Flat;
            button.BackColor = Color.White;
            button.ForeColor = UiStyle.Text;
            button.Margin = new Padding(0, 6, 8, 6);
            button.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
            button.Cursor = Cursors.Hand;
        }
        playPauseButton.Text = "暂停";
        backToEventButton.Text = "回到事件";
        seekBar.Dock = DockStyle.Fill;
        seekBar.Minimum = 0;
        seekBar.Maximum = 1000;
        seekBar.TickStyle = TickStyle.None;
        seekBar.AutoSize = false;
        seekBar.Height = 30;
        timeLabel.Dock = DockStyle.Fill;
        timeLabel.TextAlign = ContentAlignment.MiddleRight;
        timeLabel.ForeColor = UiStyle.Text;
        timeLabel.Text = "00:00:00 / 00:00:00";

        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(1100, 760);
        MinimumSize = new Size(760, 520);
        Font = new Font("Microsoft YaHei UI", 9.5F);
        StartPosition = FormStartPosition.CenterParent;
        Text = "录像回放";
        Controls.Add(layout);
        layout.ResumeLayout(false);
        controlPanel.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)seekBar).EndInit();
        ResumeLayout(false);
    }

    #endregion
}
