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
        layout.RowCount = 3;
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 92F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
        layout.Dock = DockStyle.Fill;
        //
        // actions
        //
        actions.AutoScroll = true;
        actions.Dock = DockStyle.Fill;
        scan_button.AutoSize = true;
        scan_button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        scan_button.BackColor = Color.White;
        scan_button.Cursor = Cursors.Hand;
        scan_button.FlatStyle = FlatStyle.Flat;
        scan_button.ForeColor = Color.FromArgb(31, 45, 61);
        scan_button.Margin = new Padding(0, 0, 8, 4);
        scan_button.MinimumSize = new Size(88, 34);
        scan_button.Padding = new Padding(10, 3, 10, 3);
        scan_button.Text = "搜索相机";
        scan_button.UseVisualStyleBackColor = false;
        scan_button.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        cameras.DropDownStyle = ComboBoxStyle.DropDownList;
        cameras.Width = 180;
        save_button.AutoSize = true;
        save_button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        save_button.BackColor = Color.White;
        save_button.Cursor = Cursors.Hand;
        save_button.FlatStyle = FlatStyle.Flat;
        save_button.ForeColor = Color.FromArgb(31, 45, 61);
        save_button.Margin = new Padding(0, 0, 8, 4);
        save_button.MinimumSize = new Size(88, 34);
        save_button.Padding = new Padding(10, 3, 10, 3);
        save_button.Text = "保存设置";
        save_button.UseVisualStyleBackColor = false;
        save_button.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        preview_button.AutoSize = true;
        preview_button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        preview_button.BackColor = Color.White;
        preview_button.Cursor = Cursors.Hand;
        preview_button.FlatStyle = FlatStyle.Flat;
        preview_button.ForeColor = Color.FromArgb(31, 45, 61);
        preview_button.Margin = new Padding(0, 0, 8, 4);
        preview_button.MinimumSize = new Size(88, 34);
        preview_button.Padding = new Padding(10, 3, 10, 3);
        preview_button.Text = "实时预览";
        preview_button.UseVisualStyleBackColor = false;
        preview_button.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        manual_button.AutoSize = true;
        manual_button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        manual_button.BackColor = Color.White;
        manual_button.Cursor = Cursors.Hand;
        manual_button.FlatStyle = FlatStyle.Flat;
        manual_button.ForeColor = Color.FromArgb(31, 45, 61);
        manual_button.Margin = new Padding(0, 0, 8, 4);
        manual_button.MinimumSize = new Size(88, 34);
        manual_button.Padding = new Padding(10, 3, 10, 3);
        manual_button.Text = "拍照并检测";
        manual_button.UseVisualStyleBackColor = false;
        manual_button.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        start_button.AutoSize = true;
        start_button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        start_button.BackColor = Color.FromArgb(0, 123, 137);
        start_button.Cursor = Cursors.Hand;
        start_button.FlatStyle = FlatStyle.Flat;
        start_button.ForeColor = Color.White;
        start_button.Margin = new Padding(0, 0, 8, 4);
        start_button.MinimumSize = new Size(88, 34);
        start_button.Padding = new Padding(10, 3, 10, 3);
        start_button.Text = "开始联机";
        start_button.UseVisualStyleBackColor = false;
        start_button.FlatAppearance.BorderColor = Color.FromArgb(0, 123, 137);
        stop_button.AutoSize = true;
        stop_button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        stop_button.BackColor = Color.White;
        stop_button.Cursor = Cursors.Hand;
        stop_button.FlatStyle = FlatStyle.Flat;
        stop_button.ForeColor = Color.FromArgb(31, 45, 61);
        stop_button.Margin = new Padding(0, 0, 8, 4);
        stop_button.MinimumSize = new Size(88, 34);
        stop_button.Padding = new Padding(10, 3, 10, 3);
        stop_button.Text = "停止联机";
        stop_button.UseVisualStyleBackColor = false;
        stop_button.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        actions.Controls.Add(scan_button);
        actions.Controls.Add(cameras);
        actions.Controls.Add(save_button);
        actions.Controls.Add(preview_button);
        actions.Controls.Add(manual_button);
        actions.Controls.Add(start_button);
        actions.Controls.Add(stop_button);
        //
        // editor
        //
        editor.Dock = DockStyle.Fill;
        editor.ToolbarVisible = false;
        //
        // viewer
        //
        viewer.EmptyText = "搜索相机并选择序列号后，可实时预览";
        //
        // status
        //
        status.AutoSize = true;
        status.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        status.ForeColor = Color.FromArgb(31, 45, 61);
        status.Margin = new Padding(0, 0, 0, 10);
        status.Text = "离线";
        layout.Controls.Add(actions, 0, 0);
        layout.Controls.Add(editor, 0, 1);
        layout.Controls.Add(viewer, 1, 1);
        layout.Controls.Add(status, 0, 2);
        layout.SetColumnSpan(actions, 2);
        layout.SetColumnSpan(status, 2);
        Controls.Add(layout);
        Dock = DockStyle.Fill;
        layout.ResumeLayout(false);
        layout.PerformLayout();
        actions.ResumeLayout(false);
        actions.PerformLayout();
        ResumeLayout(false);
    }

    #endregion
}
