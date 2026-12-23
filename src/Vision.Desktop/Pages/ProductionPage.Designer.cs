#nullable enable
using Vision.Desktop.Controls;

namespace Vision.Desktop.Pages;

/// <summary>生产页布局由 Visual Studio Designer 维护。</summary>
partial class ProductionPage
{
    private System.ComponentModel.IContainer? components;
    private TableLayoutPanel layout = null!;
    private FlowLayoutPanel actions = null!;
    private FlowLayoutPanel summary = null!;
    private ImageViewer viewer = null!;
    private Button openButton = null!;
    private Button okButton = null!;
    private Button ngButton = null!;
    private Button runButton = null!;
    private Button plcButton = null!;
    private Button cancelButton = null!;
    private Button acknowledgeButton = null!;
    private Button resetButton = null!;
    private CheckBox binaryCheck = null!;
    private Label recipeLabel = null!;
    private Label verdictLabel = null!;
    private Label detailLabel = null!;
    private Label requestLabel = null!;
    private Label countsLabel = null!;
    private Label imageLabel = null!;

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
        actions = new FlowLayoutPanel();
        openButton = new Button();
        okButton = new Button();
        ngButton = new Button();
        runButton = new Button();
        plcButton = new Button();
        cancelButton = new Button();
        acknowledgeButton = new Button();
        resetButton = new Button();
        binaryCheck = new CheckBox();
        viewer = new ImageViewer();
        summary = new FlowLayoutPanel();
        recipeLabel = new Label();
        verdictLabel = new Label();
        detailLabel = new Label();
        requestLabel = new Label();
        countsLabel = new Label();
        imageLabel = new Label();
        layout.SuspendLayout();
        actions.SuspendLayout();
        summary.SuspendLayout();
        SuspendLayout();
        //
        // layout
        //
        layout.ColumnCount = 2;
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 275F));
        layout.RowCount = 3;
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 92F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
        layout.Dock = DockStyle.Fill;
        //
        // actions
        //
        actions.AutoScroll = true;
        actions.Dock = DockStyle.Fill;
        actions.Padding = new Padding(0, 0, 0, 4);
        openButton.AutoSize = true;
        openButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        openButton.BackColor = Color.White;
        openButton.Cursor = Cursors.Hand;
        openButton.FlatStyle = FlatStyle.Flat;
        openButton.ForeColor = Color.FromArgb(31, 45, 61);
        openButton.Margin = new Padding(0, 0, 8, 4);
        openButton.MinimumSize = new Size(88, 34);
        openButton.Padding = new Padding(10, 3, 10, 3);
        openButton.Text = "打开图片";
        openButton.UseVisualStyleBackColor = false;
        openButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        okButton.AutoSize = true;
        okButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        okButton.BackColor = Color.White;
        okButton.Cursor = Cursors.Hand;
        okButton.FlatStyle = FlatStyle.Flat;
        okButton.ForeColor = Color.FromArgb(31, 45, 61);
        okButton.Margin = new Padding(0, 0, 8, 4);
        okButton.MinimumSize = new Size(88, 34);
        okButton.Padding = new Padding(10, 3, 10, 3);
        okButton.Text = "示例 OK";
        okButton.UseVisualStyleBackColor = false;
        okButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        ngButton.AutoSize = true;
        ngButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        ngButton.BackColor = Color.White;
        ngButton.Cursor = Cursors.Hand;
        ngButton.FlatStyle = FlatStyle.Flat;
        ngButton.ForeColor = Color.FromArgb(31, 45, 61);
        ngButton.Margin = new Padding(0, 0, 8, 4);
        ngButton.MinimumSize = new Size(88, 34);
        ngButton.Padding = new Padding(10, 3, 10, 3);
        ngButton.Text = "示例 NG";
        ngButton.UseVisualStyleBackColor = false;
        ngButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        runButton.AutoSize = true;
        runButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        runButton.BackColor = Color.FromArgb(0, 123, 137);
        runButton.Cursor = Cursors.Hand;
        runButton.FlatStyle = FlatStyle.Flat;
        runButton.ForeColor = Color.White;
        runButton.Margin = new Padding(0, 0, 8, 4);
        runButton.MinimumSize = new Size(88, 34);
        runButton.Padding = new Padding(10, 3, 10, 3);
        runButton.Text = "手动检测";
        runButton.UseVisualStyleBackColor = false;
        runButton.FlatAppearance.BorderColor = Color.FromArgb(0, 123, 137);
        plcButton.AutoSize = true;
        plcButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        plcButton.BackColor = Color.White;
        plcButton.Cursor = Cursors.Hand;
        plcButton.FlatStyle = FlatStyle.Flat;
        plcButton.ForeColor = Color.FromArgb(31, 45, 61);
        plcButton.Margin = new Padding(0, 0, 8, 4);
        plcButton.MinimumSize = new Size(88, 34);
        plcButton.Padding = new Padding(10, 3, 10, 3);
        plcButton.Text = "模拟 PLC 请求";
        plcButton.UseVisualStyleBackColor = false;
        plcButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        cancelButton.AutoSize = true;
        cancelButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        cancelButton.BackColor = Color.White;
        cancelButton.Cursor = Cursors.Hand;
        cancelButton.FlatStyle = FlatStyle.Flat;
        cancelButton.ForeColor = Color.FromArgb(31, 45, 61);
        cancelButton.Margin = new Padding(0, 0, 8, 4);
        cancelButton.MinimumSize = new Size(88, 34);
        cancelButton.Padding = new Padding(10, 3, 10, 3);
        cancelButton.Text = "取消检测";
        cancelButton.UseVisualStyleBackColor = false;
        cancelButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        acknowledgeButton.AutoSize = true;
        acknowledgeButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        acknowledgeButton.BackColor = Color.White;
        acknowledgeButton.Cursor = Cursors.Hand;
        acknowledgeButton.FlatStyle = FlatStyle.Flat;
        acknowledgeButton.ForeColor = Color.FromArgb(31, 45, 61);
        acknowledgeButton.Margin = new Padding(0, 0, 8, 4);
        acknowledgeButton.MinimumSize = new Size(88, 34);
        acknowledgeButton.Padding = new Padding(10, 3, 10, 3);
        acknowledgeButton.Text = "模拟 PLC 确认";
        acknowledgeButton.UseVisualStyleBackColor = false;
        acknowledgeButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        resetButton.AutoSize = true;
        resetButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        resetButton.BackColor = Color.White;
        resetButton.Cursor = Cursors.Hand;
        resetButton.FlatStyle = FlatStyle.Flat;
        resetButton.ForeColor = Color.FromArgb(31, 45, 61);
        resetButton.Margin = new Padding(0, 0, 8, 4);
        resetButton.MinimumSize = new Size(88, 34);
        resetButton.Padding = new Padding(10, 3, 10, 3);
        resetButton.Text = "故障复位";
        resetButton.UseVisualStyleBackColor = false;
        resetButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        binaryCheck.AutoSize = true;
        binaryCheck.Checked = true;
        binaryCheck.Margin = new Padding(4, 8, 0, 0);
        binaryCheck.Text = "显示结果图";
        actions.Controls.Add(openButton);
        actions.Controls.Add(okButton);
        actions.Controls.Add(ngButton);
        actions.Controls.Add(runButton);
        actions.Controls.Add(plcButton);
        actions.Controls.Add(cancelButton);
        actions.Controls.Add(acknowledgeButton);
        actions.Controls.Add(resetButton);
        actions.Controls.Add(binaryCheck);
        //
        // summary
        //
        summary.AutoScroll = true;
        summary.BackColor = Color.White;
        summary.Dock = DockStyle.Fill;
        summary.FlowDirection = FlowDirection.TopDown;
        summary.Margin = new Padding(12, 0, 0, 0);
        summary.Padding = new Padding(18);
        summary.WrapContents = false;
        recipeLabel.AutoSize = true;
        recipeLabel.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        recipeLabel.ForeColor = Color.FromArgb(31, 45, 61);
        recipeLabel.Margin = new Padding(0, 0, 0, 20);
        recipeLabel.MaximumSize = new Size(225, 0);
        recipeLabel.Text = "";
        verdictLabel.AutoSize = true;
        verdictLabel.Font = new Font("Microsoft YaHei UI", 28F, FontStyle.Bold);
        verdictLabel.ForeColor = Color.FromArgb(31, 45, 61);
        verdictLabel.Margin = new Padding(0, 0, 0, 20);
        verdictLabel.MaximumSize = new Size(225, 0);
        verdictLabel.Text = "等待检测";
        detailLabel.AutoSize = true;
        detailLabel.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Regular);
        detailLabel.ForeColor = Color.FromArgb(31, 45, 61);
        detailLabel.Margin = new Padding(0, 0, 0, 20);
        detailLabel.MaximumSize = new Size(225, 0);
        detailLabel.Text = "加载示例或打开自己的图片。";
        requestLabel.AutoSize = true;
        requestLabel.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular);
        requestLabel.ForeColor = Color.FromArgb(31, 45, 61);
        requestLabel.Margin = new Padding(0, 0, 0, 20);
        requestLabel.MaximumSize = new Size(225, 0);
        requestLabel.Text = "尚无检测请求";
        countsLabel.AutoSize = true;
        countsLabel.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Regular);
        countsLabel.ForeColor = Color.FromArgb(31, 45, 61);
        countsLabel.Margin = new Padding(0, 0, 0, 20);
        countsLabel.MaximumSize = new Size(225, 0);
        countsLabel.Text = "本次会话  OK 0 / NG 0 / 异常 0";
        summary.Controls.Add(recipeLabel);
        summary.Controls.Add(verdictLabel);
        summary.Controls.Add(detailLabel);
        summary.Controls.Add(requestLabel);
        summary.Controls.Add(countsLabel);
        //
        // imageLabel
        //
        imageLabel.AutoSize = true;
        imageLabel.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular);
        imageLabel.ForeColor = Color.FromArgb(31, 45, 61);
        imageLabel.Margin = new Padding(0, 0, 0, 10);
        imageLabel.Text = "滚轮缩放 · 右键平移 · 双击适应窗口";
        imageLabel.Dock = DockStyle.Fill;
        layout.Controls.Add(actions, 0, 0);
        layout.Controls.Add(viewer, 0, 1);
        layout.Controls.Add(summary, 1, 1);
        layout.Controls.Add(imageLabel, 0, 2);
        layout.SetColumnSpan(actions, 2);
        layout.SetColumnSpan(imageLabel, 2);
        Controls.Add(layout);
        Dock = DockStyle.Fill;
        layout.ResumeLayout(false);
        layout.PerformLayout();
        actions.ResumeLayout(false);
        actions.PerformLayout();
        summary.ResumeLayout(false);
        summary.PerformLayout();
        ResumeLayout(false);
    }

    #endregion
}
