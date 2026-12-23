#nullable enable
using Vision.Desktop.Controls;

namespace Vision.Desktop.Pages;

/// <summary>检测调试页布局由 Visual Studio Designer 维护。</summary>
partial class DebugPage
{
    private System.ComponentModel.IContainer? components;
    private TableLayoutPanel root = null!;
    private FlowLayoutPanel actions = null!;
    private Button reloadRecipeButton = null!;
    private Button previewButton = null!;
    private Button clearRoiButton = null!;
    private Button publishDraftButton = null!;
    private CheckBox binaryCheck = null!;
    private ImageViewer viewer = null!;
    private PropertyGrid editor = null!;
    private Label details = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing) components?.Dispose();
        base.Dispose(disposing);
    }

    #region Component Designer generated code

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        root = new TableLayoutPanel();
        actions = new FlowLayoutPanel();
        reloadRecipeButton = new Button();
        previewButton = new Button();
        clearRoiButton = new Button();
        publishDraftButton = new Button();
        binaryCheck = new CheckBox();
        viewer = new ImageViewer();
        editor = new PropertyGrid();
        details = new Label();
        root.SuspendLayout();
        actions.SuspendLayout();
        SuspendLayout();
        //
        // root
        //
        root.ColumnCount = 2;
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 310F));
        root.RowCount = 3;
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 94F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));
        root.Dock = DockStyle.Fill;
        //
        // actions
        //
        actions.Dock = DockStyle.Fill;
        reloadRecipeButton.AutoSize = true;
        reloadRecipeButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        reloadRecipeButton.BackColor = Color.White;
        reloadRecipeButton.Cursor = Cursors.Hand;
        reloadRecipeButton.FlatStyle = FlatStyle.Flat;
        reloadRecipeButton.ForeColor = Color.FromArgb(31, 45, 61);
        reloadRecipeButton.Margin = new Padding(0, 0, 8, 4);
        reloadRecipeButton.MinimumSize = new Size(88, 34);
        reloadRecipeButton.Padding = new Padding(10, 3, 10, 3);
        reloadRecipeButton.Text = "重载当前配方";
        reloadRecipeButton.UseVisualStyleBackColor = false;
        reloadRecipeButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        previewButton.AutoSize = true;
        previewButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        previewButton.BackColor = Color.FromArgb(0, 123, 137);
        previewButton.Cursor = Cursors.Hand;
        previewButton.FlatStyle = FlatStyle.Flat;
        previewButton.ForeColor = Color.White;
        previewButton.Margin = new Padding(0, 0, 8, 4);
        previewButton.MinimumSize = new Size(88, 34);
        previewButton.Padding = new Padding(10, 3, 10, 3);
        previewButton.Text = "试运行草稿";
        previewButton.UseVisualStyleBackColor = false;
        previewButton.FlatAppearance.BorderColor = Color.FromArgb(0, 123, 137);
        clearRoiButton.AutoSize = true;
        clearRoiButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        clearRoiButton.BackColor = Color.White;
        clearRoiButton.Cursor = Cursors.Hand;
        clearRoiButton.FlatStyle = FlatStyle.Flat;
        clearRoiButton.ForeColor = Color.FromArgb(31, 45, 61);
        clearRoiButton.Margin = new Padding(0, 0, 8, 4);
        clearRoiButton.MinimumSize = new Size(88, 34);
        clearRoiButton.Padding = new Padding(10, 3, 10, 3);
        clearRoiButton.Text = "ROI 设为整图";
        clearRoiButton.UseVisualStyleBackColor = false;
        clearRoiButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        publishDraftButton.AutoSize = true;
        publishDraftButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        publishDraftButton.BackColor = Color.White;
        publishDraftButton.Cursor = Cursors.Hand;
        publishDraftButton.FlatStyle = FlatStyle.Flat;
        publishDraftButton.ForeColor = Color.FromArgb(31, 45, 61);
        publishDraftButton.Margin = new Padding(0, 0, 8, 4);
        publishDraftButton.MinimumSize = new Size(88, 34);
        publishDraftButton.Padding = new Padding(10, 3, 10, 3);
        publishDraftButton.Text = "前往发布草稿";
        publishDraftButton.UseVisualStyleBackColor = false;
        publishDraftButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        binaryCheck.AutoSize = true;
        binaryCheck.Margin = new Padding(4, 8, 0, 0);
        binaryCheck.Text = "显示分割图";
        actions.Controls.Add(reloadRecipeButton);
        actions.Controls.Add(previewButton);
        actions.Controls.Add(clearRoiButton);
        actions.Controls.Add(publishDraftButton);
        actions.Controls.Add(binaryCheck);
        //
        // viewer
        //
        viewer.RoiEditingEnabled = true;
        //
        // editor
        //
        editor.Dock = DockStyle.Fill;
        editor.ToolbarVisible = false;
        //
        // details
        //
        details.AutoSize = true;
        details.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular);
        details.ForeColor = Color.FromArgb(31, 45, 61);
        details.Margin = new Padding(0, 0, 0, 10);
        details.MaximumSize = new Size(1000, 0);
        details.Text = "从生产页加载图片后，可在此框选 ROI 并试运行。";
        details.Dock = DockStyle.Fill;
        root.Controls.Add(actions, 0, 0);
        root.Controls.Add(viewer, 0, 1);
        root.Controls.Add(editor, 1, 1);
        root.Controls.Add(details, 0, 2);
        root.SetColumnSpan(actions, 2);
        root.SetColumnSpan(details, 2);
        Controls.Add(root);
        Dock = DockStyle.Fill;
        root.ResumeLayout(false);
        root.PerformLayout();
        actions.ResumeLayout(false);
        actions.PerformLayout();
        ResumeLayout(false);
    }

    #endregion
}
