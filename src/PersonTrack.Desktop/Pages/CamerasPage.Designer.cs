#nullable enable
using PersonTrack.Desktop.Controls;

namespace PersonTrack.Desktop.Pages;

partial class CamerasPage
{
    private System.ComponentModel.IContainer? components;
    private TableLayoutPanel layout = null!;
    private FlowLayoutPanel toolbar = null!;
    private Label titleLabel = null!;
    private Button newButton = null!;
    private Button saveButton = null!;
    private Button deleteButton = null!;
    private Button reloadButton = null!;
    private TableLayoutPanel body = null!;
    private DataGridView cameraGrid = null!;
    private TableLayoutPanel editor = null!;
    private TextBox cameraIdBox = null!;
    private TextBox cameraNameBox = null!;
    private ComboBox sourceTypeCombo = null!;
    private TextBox sourcePathBox = null!;
    private Button browseButton = null!;
    private CheckBox enabledCheck = null!;
    private Label editorHint = null!;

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
        titleLabel = new Label();
        newButton = new Button();
        saveButton = new Button();
        deleteButton = new Button();
        reloadButton = new Button();
        body = new TableLayoutPanel();
        cameraGrid = new DataGridView();
        editor = new TableLayoutPanel();
        cameraIdBox = new TextBox();
        cameraNameBox = new TextBox();
        sourceTypeCombo = new ComboBox();
        sourcePathBox = new TextBox();
        browseButton = new Button();
        enabledCheck = new CheckBox();
        editorHint = new Label();
        layout.SuspendLayout();
        toolbar.SuspendLayout();
        body.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)cameraGrid).BeginInit();
        editor.SuspendLayout();
        SuspendLayout();

        layout.Dock = DockStyle.Fill;
        layout.ColumnCount = 1;
        layout.RowCount = 2;
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.Controls.Add(toolbar, 0, 0);
        layout.Controls.Add(body, 0, 1);

        toolbar.Dock = DockStyle.Fill;
        titleLabel.AutoSize = true;
        titleLabel.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold);
        titleLabel.ForeColor = UiStyle.Text;
        titleLabel.Margin = new Padding(0, 7, 16, 0);
        titleLabel.Text = "摄像头";
        foreach (Button button in new[] { newButton, saveButton, deleteButton, reloadButton })
        {
            button.AutoSize = true;
            button.MinimumSize = new Size(80, 30);
            button.FlatStyle = FlatStyle.Flat;
            button.BackColor = Color.White;
            button.ForeColor = UiStyle.Text;
            button.Margin = new Padding(0, 3, 6, 3);
            button.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        }
        newButton.Text = "新增摄像头";
        saveButton.Text = "保存";
        deleteButton.Text = "删除";
        reloadButton.Text = "刷新";
        toolbar.Controls.Add(titleLabel);
        toolbar.Controls.Add(newButton);
        toolbar.Controls.Add(saveButton);
        toolbar.Controls.Add(deleteButton);
        toolbar.Controls.Add(reloadButton);

        body.Dock = DockStyle.Fill;
        body.ColumnCount = 2;
        body.RowCount = 1;
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55F));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45F));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        body.Controls.Add(cameraGrid, 0, 0);
        body.Controls.Add(editor, 1, 0);

        cameraGrid.Dock = DockStyle.Fill;
        cameraGrid.ReadOnly = true;
        cameraGrid.AllowUserToAddRows = false;
        cameraGrid.RowHeadersVisible = false;
        cameraGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        cameraGrid.MultiSelect = false;
        cameraGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        cameraGrid.BackgroundColor = Color.White;
        cameraGrid.BorderStyle = BorderStyle.None;
        cameraGrid.EnableHeadersVisualStyles = false;
        cameraGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(228, 236, 243);
        cameraGrid.ColumnHeadersHeight = 32;

        editor.Dock = DockStyle.Fill;
        editor.BackColor = Color.White;
        editor.Padding = new Padding(16, 12, 16, 12);
        editor.Margin = new Padding(12, 0, 0, 0);
        editor.ColumnCount = 2;
        editor.RowCount = 8;
        editor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 84F));
        editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        for (int row = 0; row < 8; row++) editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
        string[] labels = { "摄像头编号", "摄像头名称", "来源类型", "视频地址", "", "启用", "" };
        for (int index = 0; index < labels.Length; index++)
        {
            Label label = new() { Text = labels[index], AutoSize = true, Anchor = AnchorStyles.Left };
            editor.Controls.Add(label, 0, index);
        }
        cameraIdBox.Dock = DockStyle.Fill;
        cameraNameBox.Dock = DockStyle.Fill;
        sourceTypeCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        sourceTypeCombo.Items.AddRange(new object[] { "LocalFile", "Rtsp" });
        sourceTypeCombo.Dock = DockStyle.Fill;
        sourcePathBox.Dock = DockStyle.Fill;
        browseButton.Text = "浏览…";
        browseButton.Dock = DockStyle.Fill;
        enabledCheck.Text = "启用该摄像头";
        enabledCheck.AutoSize = true;
        editorHint.Text = "SourceType：LocalFile 填本地视频路径，Rtsp 填 rtsp:// 地址。多摄像头各自独立配置区域、计数线与分析会话。";
        editorHint.ForeColor = Color.FromArgb(93, 111, 130);
        editorHint.AutoSize = false;
        editorHint.Dock = DockStyle.Fill;
        editor.Controls.Add(cameraIdBox, 1, 0);
        editor.Controls.Add(cameraNameBox, 1, 1);
        editor.Controls.Add(sourceTypeCombo, 1, 2);
        editor.Controls.Add(sourcePathBox, 1, 3);
        editor.Controls.Add(browseButton, 1, 4);
        editor.Controls.Add(enabledCheck, 1, 5);
        editor.Controls.Add(editorHint, 0, 6);
        editor.SetColumnSpan(editorHint, 2);

        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Microsoft YaHei UI", 9.5F);
        Controls.Add(layout);
        layout.ResumeLayout(false);
        toolbar.ResumeLayout(false);
        body.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)cameraGrid).EndInit();
        editor.ResumeLayout(false);
        editor.PerformLayout();
        ResumeLayout(false);
    }

    #endregion
}

