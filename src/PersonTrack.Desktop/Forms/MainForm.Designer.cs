#nullable enable
using PersonTrack.Desktop.Controls;

namespace PersonTrack.Desktop.Forms;

partial class MainForm
{
    private System.ComponentModel.IContainer? components;
    private TableLayoutPanel shell = null!;
    private Panel header = null!;
    private Label titleLabel = null!;
    private Label subtitleLabel = null!;
    private Label clockLabel = null!;
    private FlowLayoutPanel nav = null!;
    private Panel content = null!;
    private Panel footer = null!;
    private Label footerLabel = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing) components?.Dispose();
        base.Dispose(disposing);
    }

    #region Component Designer generated code

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        shell = new TableLayoutPanel();
        header = new Panel();
        titleLabel = new Label();
        subtitleLabel = new Label();
        clockLabel = new Label();
        nav = new FlowLayoutPanel();
        content = new Panel();
        footer = new Panel();
        footerLabel = new Label();
        shell.SuspendLayout();
        header.SuspendLayout();
        footer.SuspendLayout();
        SuspendLayout();
        // 
        // shell
        // 
        shell.Dock = DockStyle.Fill;
        shell.ColumnCount = 1;
        shell.RowCount = 4;
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 56F));
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
        shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
        shell.Margin = Padding.Empty;
        shell.Controls.Add(header, 0, 0);
        shell.Controls.Add(nav, 0, 1);
        shell.Controls.Add(content, 0, 2);
        shell.Controls.Add(footer, 0, 3);
        // 
        // header
        // 
        header.Dock = DockStyle.Fill;
        header.BackColor = Color.FromArgb(20, 32, 50);
        header.Margin = Padding.Empty;
        titleLabel.AutoSize = true;
        titleLabel.Text = "PersonTrack · 智能人员进出计数及轨迹分析系统";
        titleLabel.Font = new Font("Microsoft YaHei UI", 14F, FontStyle.Bold);
        titleLabel.ForeColor = Color.White;
        titleLabel.Location = new Point(22, 12);
        subtitleLabel.AutoSize = true;
        subtitleLabel.Text = "YOLO 检测 · BoT-SORT 追踪 · 第一版不启用人脸识别";
        subtitleLabel.Font = new Font("Microsoft YaHei UI", 8.5F);
        subtitleLabel.ForeColor = Color.FromArgb(150, 170, 190);
        subtitleLabel.Location = new Point(24, 36);
        clockLabel.AutoSize = false;
        clockLabel.Dock = DockStyle.Right;
        clockLabel.Width = 240;
        clockLabel.TextAlign = ContentAlignment.MiddleRight;
        clockLabel.Padding = new Padding(0, 0, 24, 0);
        clockLabel.Font = new Font("Microsoft YaHei UI", 10F);
        clockLabel.ForeColor = Color.FromArgb(190, 205, 220);
        clockLabel.Text = "2026-01-01 00:00:00";
        header.Controls.Add(titleLabel);
        header.Controls.Add(subtitleLabel);
        header.Controls.Add(clockLabel);
        // 
        // nav
        // 
        nav.Dock = DockStyle.Fill;
        nav.BackColor = Color.White;
        nav.FlowDirection = FlowDirection.LeftToRight;
        nav.WrapContents = false;
        nav.Padding = new Padding(16, 5, 0, 0);
        nav.Margin = Padding.Empty;
        // 
        // content
        // 
        content.Dock = DockStyle.Fill;
        content.BackColor = UiStyle.Background;
        content.Padding = new Padding(12, 8, 12, 8);
        content.Margin = Padding.Empty;
        // 
        // footer
        // 
        footer.Dock = DockStyle.Fill;
        footer.BackColor = Color.White;
        footer.Margin = Padding.Empty;
        footerLabel.Dock = DockStyle.Fill;
        footerLabel.TextAlign = ContentAlignment.MiddleLeft;
        footerLabel.Padding = new Padding(20, 0, 0, 0);
        footerLabel.ForeColor = Color.FromArgb(93, 111, 130);
        footerLabel.Font = new Font("Microsoft YaHei UI", 8.5F);
        footerLabel.Text = "就绪";
        footer.Controls.Add(footerLabel);
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(1440, 900);
        MinimumSize = new Size(1200, 760);
        Font = new Font("Microsoft YaHei UI", 9.5F);
        Text = "PersonTrack · 智能人员进出计数及轨迹分析系统";
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(shell);
        shell.ResumeLayout(false);
        header.ResumeLayout(false);
        header.PerformLayout();
        footer.ResumeLayout(false);
        ResumeLayout(false);
    }

    #endregion
}

