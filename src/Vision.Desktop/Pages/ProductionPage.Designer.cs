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
        layout.Controls.Add(actions, 0, 0);
        layout.Controls.Add(viewer, 0, 1);
        layout.Controls.Add(summary, 1, 1);
        layout.Controls.Add(imageLabel, 0, 2);
        layout.Dock = DockStyle.Fill;
        layout.Location = new Point(0, 0);
        layout.Name = "layout";
        layout.RowCount = 3;
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 92F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
        layout.Size = new Size(1075, 770);
        layout.TabIndex = 0;
        // 
        // actions
        // 
        actions.AutoScroll = true;
        layout.SetColumnSpan(actions, 2);
        actions.Controls.Add(openButton);
        actions.Controls.Add(okButton);
        actions.Controls.Add(ngButton);
        actions.Controls.Add(runButton);
        actions.Controls.Add(plcButton);
        actions.Controls.Add(cancelButton);
        actions.Controls.Add(acknowledgeButton);
        actions.Controls.Add(resetButton);
        actions.Controls.Add(binaryCheck);
        actions.Dock = DockStyle.Fill;
        actions.Location = new Point(3, 3);
        actions.Name = "actions";
        actions.Padding = new Padding(0, 0, 0, 4);
        actions.Size = new Size(1069, 86);
        actions.TabIndex = 0;
        // 
        // openButton
        // 
        openButton.AutoSize = true;
        openButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        openButton.BackColor = Color.White;
        openButton.Cursor = Cursors.Hand;
        openButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        openButton.FlatStyle = FlatStyle.Flat;
        openButton.ForeColor = Color.FromArgb(31, 45, 61);
        openButton.Location = new Point(0, 0);
        openButton.Margin = new Padding(0, 0, 8, 4);
        openButton.MinimumSize = new Size(88, 34);
        openButton.Name = "openButton";
        openButton.Padding = new Padding(10, 3, 10, 3);
        openButton.Size = new Size(101, 38);
        openButton.TabIndex = 0;
        openButton.Text = "打开图片";
        openButton.UseVisualStyleBackColor = false;
        // 
        // okButton
        // 
        okButton.AutoSize = true;
        okButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        okButton.BackColor = Color.White;
        okButton.Cursor = Cursors.Hand;
        okButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        okButton.FlatStyle = FlatStyle.Flat;
        okButton.ForeColor = Color.FromArgb(31, 45, 61);
        okButton.Location = new Point(109, 0);
        okButton.Margin = new Padding(0, 0, 8, 4);
        okButton.MinimumSize = new Size(88, 34);
        okButton.Name = "okButton";
        okButton.Padding = new Padding(10, 3, 10, 3);
        okButton.Size = new Size(97, 38);
        okButton.TabIndex = 1;
        okButton.Text = "示例 OK";
        okButton.UseVisualStyleBackColor = false;
        // 
        // ngButton
        // 
        ngButton.AutoSize = true;
        ngButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        ngButton.BackColor = Color.White;
        ngButton.Cursor = Cursors.Hand;
        ngButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        ngButton.FlatStyle = FlatStyle.Flat;
        ngButton.ForeColor = Color.FromArgb(31, 45, 61);
        ngButton.Location = new Point(214, 0);
        ngButton.Margin = new Padding(0, 0, 8, 4);
        ngButton.MinimumSize = new Size(88, 34);
        ngButton.Name = "ngButton";
        ngButton.Padding = new Padding(10, 3, 10, 3);
        ngButton.Size = new Size(98, 38);
        ngButton.TabIndex = 2;
        ngButton.Text = "示例 NG";
        ngButton.UseVisualStyleBackColor = false;
        // 
        // runButton
        // 
        runButton.AutoSize = true;
        runButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        runButton.BackColor = Color.FromArgb(0, 123, 137);
        runButton.Cursor = Cursors.Hand;
        runButton.FlatAppearance.BorderColor = Color.FromArgb(0, 123, 137);
        runButton.FlatStyle = FlatStyle.Flat;
        runButton.ForeColor = Color.White;
        runButton.Location = new Point(320, 0);
        runButton.Margin = new Padding(0, 0, 8, 4);
        runButton.MinimumSize = new Size(88, 34);
        runButton.Name = "runButton";
        runButton.Padding = new Padding(10, 3, 10, 3);
        runButton.Size = new Size(101, 38);
        runButton.TabIndex = 3;
        runButton.Text = "手动检测";
        runButton.UseVisualStyleBackColor = false;
        // 
        // plcButton
        // 
        plcButton.AutoSize = true;
        plcButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        plcButton.BackColor = Color.White;
        plcButton.Cursor = Cursors.Hand;
        plcButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        plcButton.FlatStyle = FlatStyle.Flat;
        plcButton.ForeColor = Color.FromArgb(31, 45, 61);
        plcButton.Location = new Point(429, 0);
        plcButton.Margin = new Padding(0, 0, 8, 4);
        plcButton.MinimumSize = new Size(88, 34);
        plcButton.Name = "plcButton";
        plcButton.Padding = new Padding(10, 3, 10, 3);
        plcButton.Size = new Size(136, 38);
        plcButton.TabIndex = 4;
        plcButton.Text = "模拟 PLC 请求";
        plcButton.UseVisualStyleBackColor = false;
        // 
        // cancelButton
        // 
        cancelButton.AutoSize = true;
        cancelButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        cancelButton.BackColor = Color.White;
        cancelButton.Cursor = Cursors.Hand;
        cancelButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        cancelButton.FlatStyle = FlatStyle.Flat;
        cancelButton.ForeColor = Color.FromArgb(31, 45, 61);
        cancelButton.Location = new Point(573, 0);
        cancelButton.Margin = new Padding(0, 0, 8, 4);
        cancelButton.MinimumSize = new Size(88, 34);
        cancelButton.Name = "cancelButton";
        cancelButton.Padding = new Padding(10, 3, 10, 3);
        cancelButton.Size = new Size(101, 38);
        cancelButton.TabIndex = 5;
        cancelButton.Text = "取消检测";
        cancelButton.UseVisualStyleBackColor = false;
        // 
        // acknowledgeButton
        // 
        acknowledgeButton.AutoSize = true;
        acknowledgeButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        acknowledgeButton.BackColor = Color.White;
        acknowledgeButton.Cursor = Cursors.Hand;
        acknowledgeButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        acknowledgeButton.FlatStyle = FlatStyle.Flat;
        acknowledgeButton.ForeColor = Color.FromArgb(31, 45, 61);
        acknowledgeButton.Location = new Point(682, 0);
        acknowledgeButton.Margin = new Padding(0, 0, 8, 4);
        acknowledgeButton.MinimumSize = new Size(88, 34);
        acknowledgeButton.Name = "acknowledgeButton";
        acknowledgeButton.Padding = new Padding(10, 3, 10, 3);
        acknowledgeButton.Size = new Size(136, 38);
        acknowledgeButton.TabIndex = 6;
        acknowledgeButton.Text = "模拟 PLC 确认";
        acknowledgeButton.UseVisualStyleBackColor = false;
        // 
        // resetButton
        // 
        resetButton.AutoSize = true;
        resetButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        resetButton.BackColor = Color.White;
        resetButton.Cursor = Cursors.Hand;
        resetButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        resetButton.FlatStyle = FlatStyle.Flat;
        resetButton.ForeColor = Color.FromArgb(31, 45, 61);
        resetButton.Location = new Point(826, 0);
        resetButton.Margin = new Padding(0, 0, 8, 4);
        resetButton.MinimumSize = new Size(88, 34);
        resetButton.Name = "resetButton";
        resetButton.Padding = new Padding(10, 3, 10, 3);
        resetButton.Size = new Size(101, 38);
        resetButton.TabIndex = 7;
        resetButton.Text = "故障复位";
        resetButton.UseVisualStyleBackColor = false;
        // 
        // binaryCheck
        // 
        binaryCheck.AutoSize = true;
        binaryCheck.Checked = true;
        binaryCheck.CheckState = CheckState.Checked;
        binaryCheck.Location = new Point(939, 8);
        binaryCheck.Margin = new Padding(4, 8, 0, 0);
        binaryCheck.Name = "binaryCheck";
        binaryCheck.Size = new Size(106, 24);
        binaryCheck.TabIndex = 8;
        binaryCheck.Text = "显示结果图";
        // 
        // viewer
        // 
        viewer.BackColor = Color.FromArgb(24, 36, 51);
        viewer.Dock = DockStyle.Fill;
        viewer.EmptyText = "打开图片或加载示例，开始离线检测";
        viewer.ImageRoi = new Rectangle(0, 0, 0, 0);
        viewer.Location = new Point(3, 95);
        viewer.Name = "viewer";
        viewer.RoiEditingEnabled = false;
        viewer.Size = new Size(794, 644);
        viewer.TabIndex = 1;
        // 
        // summary
        // 
        summary.AutoScroll = true;
        summary.BackColor = Color.White;
        summary.Controls.Add(recipeLabel);
        summary.Controls.Add(verdictLabel);
        summary.Controls.Add(detailLabel);
        summary.Controls.Add(requestLabel);
        summary.Controls.Add(countsLabel);
        summary.Dock = DockStyle.Fill;
        summary.FlowDirection = FlowDirection.TopDown;
        summary.Location = new Point(812, 92);
        summary.Margin = new Padding(12, 0, 0, 0);
        summary.Name = "summary";
        summary.Padding = new Padding(18);
        summary.Size = new Size(263, 650);
        summary.TabIndex = 2;
        summary.WrapContents = false;
        // 
        // recipeLabel
        // 
        recipeLabel.AutoSize = true;
        recipeLabel.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        recipeLabel.ForeColor = Color.FromArgb(31, 45, 61);
        recipeLabel.Location = new Point(18, 18);
        recipeLabel.Margin = new Padding(0, 0, 0, 20);
        recipeLabel.MaximumSize = new Size(225, 0);
        recipeLabel.Name = "recipeLabel";
        recipeLabel.Size = new Size(0, 24);
        recipeLabel.TabIndex = 0;
        // 
        // verdictLabel
        // 
        verdictLabel.AutoSize = true;
        verdictLabel.Font = new Font("Microsoft YaHei UI", 28F, FontStyle.Bold);
        verdictLabel.ForeColor = Color.FromArgb(31, 45, 61);
        verdictLabel.Location = new Point(18, 62);
        verdictLabel.Margin = new Padding(0, 0, 0, 20);
        verdictLabel.MaximumSize = new Size(225, 0);
        verdictLabel.Name = "verdictLabel";
        verdictLabel.Size = new Size(215, 62);
        verdictLabel.TabIndex = 1;
        verdictLabel.Text = "等待检测";
        // 
        // detailLabel
        // 
        detailLabel.AutoSize = true;
        detailLabel.Font = new Font("Microsoft YaHei UI", 10F);
        detailLabel.ForeColor = Color.FromArgb(31, 45, 61);
        detailLabel.Location = new Point(18, 144);
        detailLabel.Margin = new Padding(0, 0, 0, 20);
        detailLabel.MaximumSize = new Size(225, 0);
        detailLabel.Name = "detailLabel";
        detailLabel.Size = new Size(197, 46);
        detailLabel.TabIndex = 2;
        detailLabel.Text = "加载示例或打开自己的图片。";
        // 
        // requestLabel
        // 
        requestLabel.AutoSize = true;
        requestLabel.Font = new Font("Microsoft YaHei UI", 9F);
        requestLabel.ForeColor = Color.FromArgb(31, 45, 61);
        requestLabel.Location = new Point(18, 210);
        requestLabel.Margin = new Padding(0, 0, 0, 20);
        requestLabel.MaximumSize = new Size(225, 0);
        requestLabel.Name = "requestLabel";
        requestLabel.Size = new Size(99, 20);
        requestLabel.TabIndex = 3;
        requestLabel.Text = "尚无检测请求";
        // 
        // countsLabel
        // 
        countsLabel.AutoSize = true;
        countsLabel.Font = new Font("Microsoft YaHei UI", 10F);
        countsLabel.ForeColor = Color.FromArgb(31, 45, 61);
        countsLabel.Location = new Point(18, 250);
        countsLabel.Margin = new Padding(0, 0, 0, 20);
        countsLabel.MaximumSize = new Size(225, 0);
        countsLabel.Name = "countsLabel";
        countsLabel.Size = new Size(221, 46);
        countsLabel.TabIndex = 4;
        countsLabel.Text = "本次会话  OK 0 / NG 0 / 异常 0";
        // 
        // imageLabel
        // 
        imageLabel.AutoSize = true;
        layout.SetColumnSpan(imageLabel, 2);
        imageLabel.Dock = DockStyle.Fill;
        imageLabel.Font = new Font("Microsoft YaHei UI", 9F);
        imageLabel.ForeColor = Color.FromArgb(31, 45, 61);
        imageLabel.Location = new Point(0, 742);
        imageLabel.Margin = new Padding(0, 0, 0, 10);
        imageLabel.Name = "imageLabel";
        imageLabel.Size = new Size(1075, 18);
        imageLabel.TabIndex = 3;
        imageLabel.Text = "滚轮缩放 · 右键平移 · 双击适应窗口";
        // 
        // ProductionPage
        // 
        Controls.Add(layout);
        Name = "ProductionPage";
        Size = new Size(1075, 770);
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
