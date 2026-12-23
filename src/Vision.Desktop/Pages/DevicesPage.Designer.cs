#nullable enable
using Vision.Desktop.Controls;

namespace Vision.Desktop.Pages;

/// <summary>相机与设备页布局由 Visual Studio Designer 维护。</summary>
partial class DevicesPage
{
    private System.ComponentModel.IContainer? components;
    private TableLayoutPanel layout = null!;
    private FlowLayoutPanel actions = null!;
    private Button scan_button = null!;
    private ComboBox cameras = null!;
    private Button save_button = null!;
    private Button preview_button = null!;
    private Button manual_button = null!;
    private Button start_button = null!;
    private Button stop_button = null!;
    private PropertyGrid editor = null!;
    private ImageViewer viewer = null!;
    private Label status = null!;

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
        scan_button = new Button();
        cameras = new ComboBox();
        save_button = new Button();
        preview_button = new Button();
        manual_button = new Button();
        start_button = new Button();
        stop_button = new Button();
        editor = new PropertyGrid();
        viewer = new ImageViewer();
        status = new Label();
        layout.SuspendLayout();
        actions.SuspendLayout();
        SuspendLayout();
        // 
        // layout
        // 
        layout.ColumnCount = 2;
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 345F));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.Controls.Add(actions, 0, 0);
        layout.Controls.Add(editor, 0, 1);
        layout.Controls.Add(viewer, 1, 1);
        layout.Controls.Add(status, 0, 2);
        layout.Dock = DockStyle.Fill;
        layout.Location = new Point(0, 0);
        layout.Name = "layout";
        layout.RowCount = 3;
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 92F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
        layout.Size = new Size(1075, 770);
        layout.TabIndex = 0;
        // 
        // actions
        // 
        actions.AutoScroll = true;
        layout.SetColumnSpan(actions, 2);
        actions.Controls.Add(scan_button);
        actions.Controls.Add(cameras);
        actions.Controls.Add(save_button);
        actions.Controls.Add(preview_button);
        actions.Controls.Add(manual_button);
        actions.Controls.Add(start_button);
        actions.Controls.Add(stop_button);
        actions.Dock = DockStyle.Fill;
        actions.Location = new Point(3, 3);
        actions.Name = "actions";
        actions.Size = new Size(1069, 86);
        actions.TabIndex = 0;
        // 
        // scan_button
        // 
        scan_button.AutoSize = true;
        scan_button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        scan_button.BackColor = Color.White;
        scan_button.Cursor = Cursors.Hand;
        scan_button.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        scan_button.FlatStyle = FlatStyle.Flat;
        scan_button.ForeColor = Color.FromArgb(31, 45, 61);
        scan_button.Location = new Point(0, 0);
        scan_button.Margin = new Padding(0, 0, 8, 4);
        scan_button.MinimumSize = new Size(88, 34);
        scan_button.Name = "scan_button";
        scan_button.Padding = new Padding(10, 3, 10, 3);
        scan_button.Size = new Size(101, 38);
        scan_button.TabIndex = 0;
        scan_button.Text = "搜索相机";
        scan_button.UseVisualStyleBackColor = false;
        // 
        // cameras
        // 
        cameras.DropDownStyle = ComboBoxStyle.DropDownList;
        cameras.Location = new Point(112, 3);
        cameras.Name = "cameras";
        cameras.Size = new Size(180, 28);
        cameras.TabIndex = 1;
        // 
        // save_button
        // 
        save_button.AutoSize = true;
        save_button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        save_button.BackColor = Color.White;
        save_button.Cursor = Cursors.Hand;
        save_button.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        save_button.FlatStyle = FlatStyle.Flat;
        save_button.ForeColor = Color.FromArgb(31, 45, 61);
        save_button.Location = new Point(295, 0);
        save_button.Margin = new Padding(0, 0, 8, 4);
        save_button.MinimumSize = new Size(88, 34);
        save_button.Name = "save_button";
        save_button.Padding = new Padding(10, 3, 10, 3);
        save_button.Size = new Size(101, 38);
        save_button.TabIndex = 2;
        save_button.Text = "保存设置";
        save_button.UseVisualStyleBackColor = false;
        // 
        // preview_button
        // 
        preview_button.AutoSize = true;
        preview_button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        preview_button.BackColor = Color.White;
        preview_button.Cursor = Cursors.Hand;
        preview_button.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        preview_button.FlatStyle = FlatStyle.Flat;
        preview_button.ForeColor = Color.FromArgb(31, 45, 61);
        preview_button.Location = new Point(404, 0);
        preview_button.Margin = new Padding(0, 0, 8, 4);
        preview_button.MinimumSize = new Size(88, 34);
        preview_button.Name = "preview_button";
        preview_button.Padding = new Padding(10, 3, 10, 3);
        preview_button.Size = new Size(101, 38);
        preview_button.TabIndex = 3;
        preview_button.Text = "实时预览";
        preview_button.UseVisualStyleBackColor = false;
        // 
        // manual_button
        // 
        manual_button.AutoSize = true;
        manual_button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        manual_button.BackColor = Color.White;
        manual_button.Cursor = Cursors.Hand;
        manual_button.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        manual_button.FlatStyle = FlatStyle.Flat;
        manual_button.ForeColor = Color.FromArgb(31, 45, 61);
        manual_button.Location = new Point(513, 0);
        manual_button.Margin = new Padding(0, 0, 8, 4);
        manual_button.MinimumSize = new Size(88, 34);
        manual_button.Name = "manual_button";
        manual_button.Padding = new Padding(10, 3, 10, 3);
        manual_button.Size = new Size(116, 38);
        manual_button.TabIndex = 4;
        manual_button.Text = "拍照并检测";
        manual_button.UseVisualStyleBackColor = false;
        // 
        // start_button
        // 
        start_button.AutoSize = true;
        start_button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        start_button.BackColor = Color.FromArgb(0, 123, 137);
        start_button.Cursor = Cursors.Hand;
        start_button.FlatAppearance.BorderColor = Color.FromArgb(0, 123, 137);
        start_button.FlatStyle = FlatStyle.Flat;
        start_button.ForeColor = Color.White;
        start_button.Location = new Point(637, 0);
        start_button.Margin = new Padding(0, 0, 8, 4);
        start_button.MinimumSize = new Size(88, 34);
        start_button.Name = "start_button";
        start_button.Padding = new Padding(10, 3, 10, 3);
        start_button.Size = new Size(101, 38);
        start_button.TabIndex = 5;
        start_button.Text = "开始联机";
        start_button.UseVisualStyleBackColor = false;
        // 
        // stop_button
        // 
        stop_button.AutoSize = true;
        stop_button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        stop_button.BackColor = Color.White;
        stop_button.Cursor = Cursors.Hand;
        stop_button.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        stop_button.FlatStyle = FlatStyle.Flat;
        stop_button.ForeColor = Color.FromArgb(31, 45, 61);
        stop_button.Location = new Point(746, 0);
        stop_button.Margin = new Padding(0, 0, 8, 4);
        stop_button.MinimumSize = new Size(88, 34);
        stop_button.Name = "stop_button";
        stop_button.Padding = new Padding(10, 3, 10, 3);
        stop_button.Size = new Size(101, 38);
        stop_button.TabIndex = 6;
        stop_button.Text = "停止联机";
        stop_button.UseVisualStyleBackColor = false;
        // 
        // editor
        // 
        editor.Dock = DockStyle.Fill;
        editor.Location = new Point(3, 95);
        editor.Name = "editor";
        editor.Size = new Size(339, 642);
        editor.TabIndex = 1;
        editor.ToolbarVisible = false;
        // 
        // viewer
        // 
        viewer.BackColor = Color.FromArgb(24, 36, 51);
        viewer.Dock = DockStyle.Fill;
        viewer.EmptyText = "搜索相机并选择序列号后，可实时预览";
        viewer.ImageRoi = new Rectangle(0, 0, 0, 0);
        viewer.Location = new Point(348, 95);
        viewer.Name = "viewer";
        viewer.RoiEditingEnabled = false;
        viewer.Size = new Size(724, 642);
        viewer.TabIndex = 2;
        // 
        // status
        // 
        status.AutoSize = true;
        layout.SetColumnSpan(status, 2);
        status.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        status.ForeColor = Color.FromArgb(31, 45, 61);
        status.Location = new Point(0, 740);
        status.Margin = new Padding(0, 0, 0, 10);
        status.Name = "status";
        status.Size = new Size(44, 20);
        status.TabIndex = 3;
        status.Text = "离线";
        // 
        // DevicesPage
        // 
        Controls.Add(layout);
        Name = "DevicesPage";
        Size = new Size(1075, 770);
        layout.ResumeLayout(false);
        layout.PerformLayout();
        actions.ResumeLayout(false);
        actions.PerformLayout();
        ResumeLayout(false);
    }

    #endregion
}
