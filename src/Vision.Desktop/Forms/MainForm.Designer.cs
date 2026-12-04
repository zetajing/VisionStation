#nullable enable
using Vision.Desktop.Controls;

namespace Vision.Desktop.Forms;

partial class MainForm
{
    private System.ComponentModel.IContainer? components;
    private TableLayoutPanel shell = null!;
    private FlowLayoutPanel sidebar = null!;
    private Panel content = null!;
    private Label pageTitle = null!;
    private Label modeLabel = null!;
    private Label footer = null!;

    /// <summary>主窗体保持标准 Designer 结构；业务事件在 MainForm.cs 中连接。</summary>
    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        shell = new TableLayoutPanel();
        sidebar = new FlowLayoutPanel();
        content = new Panel();
        pageTitle = new Label();
        modeLabel = new Label();
        footer = new Label();
        Panel header = new Panel();
        Label brand = new Label();
        SuspendLayout();
        shell.Dock = DockStyle.Fill;
        shell.ColumnCount = 2;
        shell.RowCount = 3;
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 185));
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        shell.Margin = Padding.Empty;
        sidebar.Dock = DockStyle.Fill;
        sidebar.BackColor = UiStyle.Sidebar;
        sidebar.FlowDirection = FlowDirection.TopDown;
        sidebar.WrapContents = false;
        sidebar.Padding = new Padding(13, 22, 10, 12);
        sidebar.Margin = Padding.Empty;
        brand.Text = "VISION\nSTATION";
        brand.Font = new Font("Segoe UI", 18, FontStyle.Bold);
        brand.ForeColor = Color.White;
        brand.Size = new Size(155, 95);
        brand.Margin = new Padding(4, 0, 0, 28);
        sidebar.Controls.Add(brand);
        shell.Controls.Add(sidebar, 0, 0);
        shell.SetRowSpan(sidebar, 3);
        header.Dock = DockStyle.Fill;
        header.BackColor = Color.White;
        header.Margin = Padding.Empty;
        pageTitle.Text = "生产运行";
        pageTitle.Font = new Font("Microsoft YaHei UI", 16, FontStyle.Bold);
        pageTitle.ForeColor = UiStyle.Text;
        pageTitle.Location = new Point(22, 10);
        pageTitle.Size = new Size(470, 34);
        modeLabel.Text = "离线模式  /  PLC 模拟器  /  工位就绪";
        modeLabel.Font = new Font("Microsoft YaHei UI", 9);
        modeLabel.ForeColor = Color.FromArgb(116, 89, 37);
        modeLabel.Location = new Point(24, 47);
        modeLabel.Size = new Size(850, 23);
        modeLabel.AutoSize = true;
        header.Controls.Add(pageTitle);
        header.Controls.Add(modeLabel);
        shell.Controls.Add(header, 1, 0);
        content.Dock = DockStyle.Fill;
        content.Padding = new Padding(18, 16, 18, 10);
        content.Margin = Padding.Empty;
        content.BackColor = UiStyle.Background;
        shell.Controls.Add(content, 1, 1);
        footer.Text = "VisionStation";
        footer.Dock = DockStyle.Fill;
        footer.TextAlign = ContentAlignment.MiddleLeft;
        footer.Padding = new Padding(20, 0, 0, 0);
        footer.ForeColor = Color.FromArgb(93, 111, 130);
        footer.BackColor = Color.White;
        footer.Margin = Padding.Empty;
        shell.Controls.Add(footer, 1, 2);
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(1440, 900);
        MinimumSize = new Size(1160, 760);
        Font = new Font("Microsoft YaHei UI", 9.5f);
        Text = "VisionStation · 工业视觉软件";
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(shell);
        ResumeLayout(false);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            components?.Dispose();
            DisposePages();
        }
        base.Dispose(disposing);
    }
}
