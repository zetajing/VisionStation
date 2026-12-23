#nullable enable

namespace Vision.Desktop.Pages;

/// <summary>标定管理页布局由 Visual Studio Designer 维护。</summary>
partial class CalibrationPage
{
    private System.ComponentModel.IContainer? components;
    private FlowLayoutPanel stack = null!;
    private Label descriptionLabel = null!;
    private Label currentUnitTitleLabel = null!;
    private Label currentUnitDetailLabel = null!;
    private Label nextStageTitleLabel = null!;
    private Label nextStageDetailLabel = null!;
    private Label acceptanceTitleLabel = null!;
    private Label acceptanceDetailLabel = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing) components?.Dispose();
        base.Dispose(disposing);
    }

    #region Component Designer generated code

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        stack = new FlowLayoutPanel();
        descriptionLabel = new Label();
        currentUnitTitleLabel = new Label();
        currentUnitDetailLabel = new Label();
        nextStageTitleLabel = new Label();
        nextStageDetailLabel = new Label();
        acceptanceTitleLabel = new Label();
        acceptanceDetailLabel = new Label();
        stack.SuspendLayout();
        SuspendLayout();
        // 
        // stack
        // 
        stack.AutoSize = true;
        stack.BackColor = Color.White;
        stack.Controls.Add(descriptionLabel);
        stack.Controls.Add(currentUnitTitleLabel);
        stack.Controls.Add(currentUnitDetailLabel);
        stack.Controls.Add(nextStageTitleLabel);
        stack.Controls.Add(nextStageDetailLabel);
        stack.Controls.Add(acceptanceTitleLabel);
        stack.Controls.Add(acceptanceDetailLabel);
        stack.Dock = DockStyle.Top;
        stack.FlowDirection = FlowDirection.TopDown;
        stack.Location = new Point(0, 0);
        stack.Name = "stack";
        stack.Padding = new Padding(22);
        stack.Size = new Size(1075, 346);
        stack.TabIndex = 0;
        stack.WrapContents = false;
        // 
        // descriptionLabel
        // 
        descriptionLabel.AutoSize = true;
        descriptionLabel.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);
        descriptionLabel.ForeColor = Color.FromArgb(31, 45, 61);
        descriptionLabel.Location = new Point(22, 22);
        descriptionLabel.Margin = new Padding(0, 0, 0, 10);
        descriptionLabel.MaximumSize = new Size(790, 0);
        descriptionLabel.Name = "descriptionLabel";
        descriptionLabel.Size = new Size(563, 26);
        descriptionLabel.TabIndex = 0;
        descriptionLabel.Text = "当前版本仅提供像素区域与数量检测，尚未实现毫米测量或标定。";
        // 
        // currentUnitTitleLabel
        // 
        currentUnitTitleLabel.AutoSize = true;
        currentUnitTitleLabel.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        currentUnitTitleLabel.ForeColor = Color.FromArgb(31, 45, 61);
        currentUnitTitleLabel.Location = new Point(22, 76);
        currentUnitTitleLabel.Margin = new Padding(0, 18, 0, 6);
        currentUnitTitleLabel.Name = "currentUnitTitleLabel";
        currentUnitTitleLabel.Size = new Size(78, 24);
        currentUnitTitleLabel.TabIndex = 1;
        currentUnitTitleLabel.Text = "当前单位";
        // 
        // currentUnitDetailLabel
        // 
        currentUnitDetailLabel.AutoSize = true;
        currentUnitDetailLabel.Font = new Font("Microsoft YaHei UI", 10F);
        currentUnitDetailLabel.ForeColor = Color.FromArgb(31, 45, 61);
        currentUnitDetailLabel.Location = new Point(22, 106);
        currentUnitDetailLabel.Margin = new Padding(0, 0, 0, 10);
        currentUnitDetailLabel.MaximumSize = new Size(790, 0);
        currentUnitDetailLabel.Name = "currentUnitDetailLabel";
        currentUnitDetailLabel.Size = new Size(757, 23);
        currentUnitDetailLabel.TabIndex = 2;
        currentUnitDetailLabel.Text = "ROI 坐标为原图像素；面积为外轮廓面积 px²，包含内孔包围的区域。数量为筛选后的外轮廓个数。";
        // 
        // nextStageTitleLabel
        // 
        nextStageTitleLabel.AutoSize = true;
        nextStageTitleLabel.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        nextStageTitleLabel.ForeColor = Color.FromArgb(31, 45, 61);
        nextStageTitleLabel.Location = new Point(22, 157);
        nextStageTitleLabel.Margin = new Padding(0, 18, 0, 6);
        nextStageTitleLabel.Name = "nextStageTitleLabel";
        nextStageTitleLabel.Size = new Size(78, 24);
        nextStageTitleLabel.TabIndex = 3;
        nextStageTitleLabel.Text = "下一阶段";
        // 
        // nextStageDetailLabel
        // 
        nextStageDetailLabel.AutoSize = true;
        nextStageDetailLabel.Font = new Font("Microsoft YaHei UI", 10F);
        nextStageDetailLabel.ForeColor = Color.FromArgb(31, 45, 61);
        nextStageDetailLabel.Location = new Point(22, 187);
        nextStageDetailLabel.Margin = new Padding(0, 0, 0, 10);
        nextStageDetailLabel.MaximumSize = new Size(790, 0);
        nextStageDetailLabel.Name = "nextStageDetailLabel";
        nextStageDetailLabel.Size = new Size(629, 23);
        nextStageDetailLabel.TabIndex = 4;
        nextStageDetailLabel.Text = "接入标定数据、独立参考尺寸验证、直线/圆拟合，再增加孔距、宽度等测量工具。";
        // 
        // acceptanceTitleLabel
        // 
        acceptanceTitleLabel.AutoSize = true;
        acceptanceTitleLabel.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        acceptanceTitleLabel.ForeColor = Color.FromArgb(31, 45, 61);
        acceptanceTitleLabel.Location = new Point(22, 238);
        acceptanceTitleLabel.Margin = new Padding(0, 18, 0, 6);
        acceptanceTitleLabel.Name = "acceptanceTitleLabel";
        acceptanceTitleLabel.Size = new Size(78, 24);
        acceptanceTitleLabel.TabIndex = 5;
        acceptanceTitleLabel.Text = "验收内容";
        // 
        // acceptanceDetailLabel
        // 
        acceptanceDetailLabel.AutoSize = true;
        acceptanceDetailLabel.Font = new Font("Microsoft YaHei UI", 10F);
        acceptanceDetailLabel.ForeColor = Color.FromArgb(31, 45, 61);
        acceptanceDetailLabel.Location = new Point(22, 268);
        acceptanceDetailLabel.Margin = new Padding(0, 0, 0, 10);
        acceptanceDetailLabel.MaximumSize = new Size(790, 0);
        acceptanceDetailLabel.Name = "acceptanceDetailLabel";
        acceptanceDetailLabel.Size = new Size(775, 46);
        acceptanceDetailLabel.TabIndex = 6;
        acceptanceDetailLabel.Text = "需要在实际光学与安装条件下检查偏差、重复性、重新放置以及视野位置变化。当前合成图像只用于验证软件流程。";
        // 
        // CalibrationPage
        // 
        AutoScroll = true;
        Controls.Add(stack);
        Name = "CalibrationPage";
        Size = new Size(1075, 770);
        stack.ResumeLayout(false);
        stack.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion
}
