#nullable enable

namespace Vision.Desktop.Pages;

/// <summary>报警日志页布局由 Visual Studio Designer 维护。</summary>
partial class LogPage
{
    private System.ComponentModel.IContainer? components;
    private TableLayoutPanel layout = null!;
    private FlowLayoutPanel actions = null!;
    private Button refreshButton = null!;
    private TextBox text = null!;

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
        refreshButton = new Button();
        text = new TextBox();
        layout.SuspendLayout();
        actions.SuspendLayout();
        SuspendLayout();
        //
        // layout
        //
        layout.ColumnCount = 1;
        layout.RowCount = 2;
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.Dock = DockStyle.Fill;
        //
        // actions
        //
        actions.Dock = DockStyle.Fill;
        refreshButton.AutoSize = true;
        refreshButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        refreshButton.BackColor = Color.White;
        refreshButton.Cursor = Cursors.Hand;
        refreshButton.FlatStyle = FlatStyle.Flat;
        refreshButton.ForeColor = Color.FromArgb(31, 45, 61);
        refreshButton.Margin = new Padding(0, 0, 8, 4);
        refreshButton.MinimumSize = new Size(88, 34);
        refreshButton.Padding = new Padding(10, 3, 10, 3);
        refreshButton.Text = "刷新日志";
        refreshButton.UseVisualStyleBackColor = false;
        refreshButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        actions.Controls.Add(refreshButton);
        //
        // text
        //
        text.BackColor = Color.White;
        text.BorderStyle = BorderStyle.None;
        text.Dock = DockStyle.Fill;
        text.Font = new Font("Consolas", 10F);
        text.Multiline = true;
        text.ReadOnly = true;
        text.ScrollBars = ScrollBars.Both;
        text.WordWrap = false;
        layout.Controls.Add(actions, 0, 0);
        layout.Controls.Add(text, 0, 1);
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
