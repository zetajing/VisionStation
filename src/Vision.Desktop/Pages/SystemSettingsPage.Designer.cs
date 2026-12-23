#nullable enable

namespace Vision.Desktop.Pages;

/// <summary>系统设置页布局由 Visual Studio Designer 维护。</summary>
partial class SystemSettingsPage
{
    private System.ComponentModel.IContainer? components;
    private FlowLayoutPanel stack = null!;
    private Label descriptionLabel = null!;
    private Label dataDirectoryTitleLabel = null!;
    private Label dataDirectoryLabel = null!;
    private Label storageTitleLabel = null!;
    private Label storageDetailLabel = null!;
    private Label recipeTitleLabel = null!;
    private Label recipeDetailLabel = null!;
    private Label permissionTitleLabel = null!;
    private Label permissionDetailLabel = null!;
    private Label deviceTitleLabel = null!;
    private Label deviceDetailLabel = null!;
    private Button openDirectoryButton = null!;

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
        dataDirectoryTitleLabel = new Label();
        dataDirectoryLabel = new Label();
        storageTitleLabel = new Label();
        storageDetailLabel = new Label();
        recipeTitleLabel = new Label();
        recipeDetailLabel = new Label();
        permissionTitleLabel = new Label();
        permissionDetailLabel = new Label();
        deviceTitleLabel = new Label();
        deviceDetailLabel = new Label();
        openDirectoryButton = new Button();
        stack.SuspendLayout();
        SuspendLayout();
        //
        // stack
        //
        stack.AutoSize = true;
        stack.BackColor = Color.White;
        stack.Dock = DockStyle.Top;
        stack.FlowDirection = FlowDirection.TopDown;
        stack.Padding = new Padding(22);
        stack.WrapContents = false;
        descriptionLabel.AutoSize = true;
        descriptionLabel.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);
        descriptionLabel.ForeColor = Color.FromArgb(31, 45, 61);
        descriptionLabel.Margin = new Padding(0, 0, 0, 10);
        descriptionLabel.MaximumSize = new Size(790, 0);
        descriptionLabel.Text = "VisionStation · 工业视觉检测";
        dataDirectoryTitleLabel.AutoSize = true;
        dataDirectoryTitleLabel.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        dataDirectoryTitleLabel.ForeColor = Color.FromArgb(31, 45, 61);
        dataDirectoryTitleLabel.Margin = new Padding(0, 18, 0, 6);
        dataDirectoryTitleLabel.Text = "运行数据目录";
        dataDirectoryLabel.AutoSize = true;
        dataDirectoryLabel.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Regular);
        dataDirectoryLabel.ForeColor = Color.FromArgb(31, 45, 61);
        dataDirectoryLabel.Margin = new Padding(0, 0, 0, 10);
        dataDirectoryLabel.MaximumSize = new Size(790, 0);
        dataDirectoryLabel.Text = "";
        storageTitleLabel.AutoSize = true;
        storageTitleLabel.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        storageTitleLabel.ForeColor = Color.FromArgb(31, 45, 61);
        storageTitleLabel.Margin = new Padding(0, 18, 0, 6);
        storageTitleLabel.Text = "存图";
        storageDetailLabel.AutoSize = true;
        storageDetailLabel.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Regular);
        storageDetailLabel.ForeColor = Color.FromArgb(31, 45, 61);
        storageDetailLabel.Margin = new Padding(0, 0, 0, 10);
        storageDetailLabel.MaximumSize = new Size(790, 0);
        storageDetailLabel.Text = "原图和结果图按 OK、NG 和日期存放。历史记录页可以直接打开存图目录。";
        recipeTitleLabel.AutoSize = true;
        recipeTitleLabel.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        recipeTitleLabel.ForeColor = Color.FromArgb(31, 45, 61);
        recipeTitleLabel.Margin = new Padding(0, 18, 0, 6);
        recipeTitleLabel.Text = "配方";
        recipeDetailLabel.AutoSize = true;
        recipeDetailLabel.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Regular);
        recipeDetailLabel.ForeColor = Color.FromArgb(31, 45, 61);
        recipeDetailLabel.Margin = new Padding(0, 0, 0, 10);
        recipeDetailLabel.MaximumSize = new Size(790, 0);
        recipeDetailLabel.Text = "发布版本单独保存。重启时恢复上次明确启用的版本。";
        permissionTitleLabel.AutoSize = true;
        permissionTitleLabel.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        permissionTitleLabel.ForeColor = Color.FromArgb(31, 45, 61);
        permissionTitleLabel.Margin = new Padding(0, 18, 0, 6);
        permissionTitleLabel.Text = "用户与权限 · 待实现";
        permissionDetailLabel.AutoSize = true;
        permissionDetailLabel.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Regular);
        permissionDetailLabel.ForeColor = Color.FromArgb(31, 45, 61);
        permissionDetailLabel.Margin = new Padding(0, 0, 0, 10);
        permissionDetailLabel.MaximumSize = new Size(790, 0);
        permissionDetailLabel.Text = "当前没有账户登录和权限校验，所有操作面向开发调试。生产部署前需接入用户、角色和审计。";
        deviceTitleLabel.AutoSize = true;
        deviceTitleLabel.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        deviceTitleLabel.ForeColor = Color.FromArgb(31, 45, 61);
        deviceTitleLabel.Margin = new Padding(0, 18, 0, 6);
        deviceTitleLabel.Text = "设备与联机";
        deviceDetailLabel.AutoSize = true;
        deviceDetailLabel.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Regular);
        deviceDetailLabel.ForeColor = Color.FromArgb(31, 45, 61);
        deviceDetailLabel.Margin = new Padding(0, 0, 0, 10);
        deviceDetailLabel.MaximumSize = new Size(790, 0);
        deviceDetailLabel.Text = "进入相机与设备页设置海康相机及 PLC。程序启动为离线状态。";
        openDirectoryButton.AutoSize = true;
        openDirectoryButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        openDirectoryButton.BackColor = Color.White;
        openDirectoryButton.Cursor = Cursors.Hand;
        openDirectoryButton.FlatStyle = FlatStyle.Flat;
        openDirectoryButton.ForeColor = Color.FromArgb(31, 45, 61);
        openDirectoryButton.Margin = new Padding(0, 0, 8, 4);
        openDirectoryButton.MinimumSize = new Size(88, 34);
        openDirectoryButton.Padding = new Padding(10, 3, 10, 3);
        openDirectoryButton.Text = "打开数据目录";
        openDirectoryButton.UseVisualStyleBackColor = false;
        openDirectoryButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        stack.Controls.Add(descriptionLabel);
        stack.Controls.Add(dataDirectoryTitleLabel);
        stack.Controls.Add(dataDirectoryLabel);
        stack.Controls.Add(storageTitleLabel);
        stack.Controls.Add(storageDetailLabel);
        stack.Controls.Add(recipeTitleLabel);
        stack.Controls.Add(recipeDetailLabel);
        stack.Controls.Add(permissionTitleLabel);
        stack.Controls.Add(permissionDetailLabel);
        stack.Controls.Add(deviceTitleLabel);
        stack.Controls.Add(deviceDetailLabel);
        stack.Controls.Add(openDirectoryButton);
        Controls.Add(stack);
        AutoScroll = true;
        Dock = DockStyle.Fill;
        stack.ResumeLayout(false);
        stack.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion
}
