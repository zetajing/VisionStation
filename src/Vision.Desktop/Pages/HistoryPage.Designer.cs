#nullable enable

namespace Vision.Desktop.Pages;

/// <summary>历史记录页布局由 Visual Studio Designer 维护。</summary>
partial class HistoryPage
{
    private System.ComponentModel.IContainer? components;
    private TableLayoutPanel root = null!;
    private FlowLayoutPanel actions = null!;
    private Button refreshButton = null!;
    private Button viewSelectedButton = null!;
    private Button reinspectButton = null!;
    private Button openImageFolderButton = null!;
    private DataGridView grid = null!;
    private DataGridViewTextBoxColumn timeColumn = null!;
    private DataGridViewTextBoxColumn recipeColumn = null!;
    private DataGridViewTextBoxColumn sourceColumn = null!;
    private DataGridViewTextBoxColumn statusColumn = null!;
    private DataGridViewTextBoxColumn verdictColumn = null!;
    private DataGridViewTextBoxColumn countColumn = null!;
    private DataGridViewTextBoxColumn elapsedColumn = null!;
    private DataGridViewTextBoxColumn requestColumn = null!;
    private Label message = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing) components?.Dispose();
        base.Dispose(disposing);
    }

    #region Component Designer generated code

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        DataGridViewCellStyle dataGridViewCellStyle1 = new DataGridViewCellStyle();
        DataGridViewCellStyle dataGridViewCellStyle2 = new DataGridViewCellStyle();
        DataGridViewCellStyle dataGridViewCellStyle3 = new DataGridViewCellStyle();
        root = new TableLayoutPanel();
        actions = new FlowLayoutPanel();
        refreshButton = new Button();
        viewSelectedButton = new Button();
        reinspectButton = new Button();
        openImageFolderButton = new Button();
        grid = new DataGridView();
        timeColumn = new DataGridViewTextBoxColumn();
        recipeColumn = new DataGridViewTextBoxColumn();
        sourceColumn = new DataGridViewTextBoxColumn();
        statusColumn = new DataGridViewTextBoxColumn();
        verdictColumn = new DataGridViewTextBoxColumn();
        countColumn = new DataGridViewTextBoxColumn();
        elapsedColumn = new DataGridViewTextBoxColumn();
        requestColumn = new DataGridViewTextBoxColumn();
        message = new Label();
        root.SuspendLayout();
        actions.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        SuspendLayout();
        // 
        // root
        // 
        root.ColumnCount = 1;
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 20F));
        root.Controls.Add(actions, 0, 0);
        root.Controls.Add(grid, 0, 1);
        root.Controls.Add(message, 0, 2);
        root.Dock = DockStyle.Fill;
        root.Location = new Point(0, 0);
        root.Name = "root";
        root.RowCount = 3;
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
        root.Size = new Size(1075, 770);
        root.TabIndex = 0;
        // 
        // actions
        // 
        actions.Controls.Add(refreshButton);
        actions.Controls.Add(viewSelectedButton);
        actions.Controls.Add(reinspectButton);
        actions.Controls.Add(openImageFolderButton);
        actions.Dock = DockStyle.Fill;
        actions.Location = new Point(3, 3);
        actions.Name = "actions";
        actions.Size = new Size(1069, 46);
        actions.TabIndex = 0;
        // 
        // refreshButton
        // 
        refreshButton.AutoSize = true;
        refreshButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        refreshButton.BackColor = Color.White;
        refreshButton.Cursor = Cursors.Hand;
        refreshButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        refreshButton.FlatStyle = FlatStyle.Flat;
        refreshButton.ForeColor = Color.FromArgb(31, 45, 61);
        refreshButton.Location = new Point(0, 0);
        refreshButton.Margin = new Padding(0, 0, 8, 4);
        refreshButton.MinimumSize = new Size(88, 34);
        refreshButton.Name = "refreshButton";
        refreshButton.Padding = new Padding(10, 3, 10, 3);
        refreshButton.Size = new Size(101, 38);
        refreshButton.TabIndex = 0;
        refreshButton.Text = "刷新记录";
        refreshButton.UseVisualStyleBackColor = false;
        // 
        // viewSelectedButton
        // 
        viewSelectedButton.AutoSize = true;
        viewSelectedButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        viewSelectedButton.BackColor = Color.White;
        viewSelectedButton.Cursor = Cursors.Hand;
        viewSelectedButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        viewSelectedButton.FlatStyle = FlatStyle.Flat;
        viewSelectedButton.ForeColor = Color.FromArgb(31, 45, 61);
        viewSelectedButton.Location = new Point(109, 0);
        viewSelectedButton.Margin = new Padding(0, 0, 8, 4);
        viewSelectedButton.MinimumSize = new Size(88, 34);
        viewSelectedButton.Name = "viewSelectedButton";
        viewSelectedButton.Padding = new Padding(10, 3, 10, 3);
        viewSelectedButton.Size = new Size(131, 38);
        viewSelectedButton.TabIndex = 1;
        viewSelectedButton.Text = "查看所选结果";
        viewSelectedButton.UseVisualStyleBackColor = false;
        // 
        // reinspectButton
        // 
        reinspectButton.AutoSize = true;
        reinspectButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        reinspectButton.BackColor = Color.White;
        reinspectButton.Cursor = Cursors.Hand;
        reinspectButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        reinspectButton.FlatStyle = FlatStyle.Flat;
        reinspectButton.ForeColor = Color.FromArgb(31, 45, 61);
        reinspectButton.Location = new Point(248, 0);
        reinspectButton.Margin = new Padding(0, 0, 8, 4);
        reinspectButton.MinimumSize = new Size(88, 34);
        reinspectButton.Name = "reinspectButton";
        reinspectButton.Padding = new Padding(10, 3, 10, 3);
        reinspectButton.Size = new Size(146, 38);
        reinspectButton.TabIndex = 2;
        reinspectButton.Text = "用当前配方重检";
        reinspectButton.UseVisualStyleBackColor = false;
        // 
        // openImageFolderButton
        // 
        openImageFolderButton.AutoSize = true;
        openImageFolderButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        openImageFolderButton.BackColor = Color.White;
        openImageFolderButton.Cursor = Cursors.Hand;
        openImageFolderButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        openImageFolderButton.FlatStyle = FlatStyle.Flat;
        openImageFolderButton.ForeColor = Color.FromArgb(31, 45, 61);
        openImageFolderButton.Location = new Point(402, 0);
        openImageFolderButton.Margin = new Padding(0, 0, 8, 4);
        openImageFolderButton.MinimumSize = new Size(88, 34);
        openImageFolderButton.Name = "openImageFolderButton";
        openImageFolderButton.Padding = new Padding(10, 3, 10, 3);
        openImageFolderButton.Size = new Size(131, 38);
        openImageFolderButton.TabIndex = 3;
        openImageFolderButton.Text = "打开存图目录";
        openImageFolderButton.UseVisualStyleBackColor = false;
        // 
        // grid
        // 
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.AllowUserToResizeRows = false;
        dataGridViewCellStyle1.BackColor = Color.FromArgb(248, 250, 252);
        grid.AlternatingRowsDefaultCellStyle = dataGridViewCellStyle1;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.BackgroundColor = Color.White;
        grid.BorderStyle = BorderStyle.None;
        dataGridViewCellStyle2.BackColor = Color.FromArgb(228, 236, 243);
        dataGridViewCellStyle2.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
        dataGridViewCellStyle2.ForeColor = Color.FromArgb(31, 45, 61);
        grid.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle2;
        grid.ColumnHeadersHeight = 38;
        grid.Columns.AddRange(new DataGridViewColumn[] { timeColumn, recipeColumn, sourceColumn, statusColumn, verdictColumn, countColumn, elapsedColumn, requestColumn });
        dataGridViewCellStyle3.Alignment = DataGridViewContentAlignment.MiddleLeft;
        dataGridViewCellStyle3.BackColor = SystemColors.Window;
        dataGridViewCellStyle3.Font = new Font("Microsoft YaHei UI", 9F);
        dataGridViewCellStyle3.ForeColor = SystemColors.ControlText;
        dataGridViewCellStyle3.SelectionBackColor = Color.FromArgb(220, 240, 241);
        dataGridViewCellStyle3.SelectionForeColor = Color.FromArgb(31, 45, 61);
        dataGridViewCellStyle3.WrapMode = DataGridViewTriState.False;
        grid.DefaultCellStyle = dataGridViewCellStyle3;
        grid.Dock = DockStyle.Fill;
        grid.EnableHeadersVisualStyles = false;
        grid.Location = new Point(3, 55);
        grid.MultiSelect = false;
        grid.Name = "grid";
        grid.ReadOnly = true;
        grid.RowHeadersVisible = false;
        grid.RowHeadersWidth = 51;
        grid.RowTemplate.Height = 34;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.Size = new Size(1069, 682);
        grid.TabIndex = 1;
        // 
        // timeColumn
        // 
        timeColumn.FillWeight = 145F;
        timeColumn.HeaderText = "时间";
        timeColumn.MinimumWidth = 6;
        timeColumn.Name = "timeColumn";
        timeColumn.ReadOnly = true;
        // 
        // recipeColumn
        // 
        recipeColumn.FillWeight = 150F;
        recipeColumn.HeaderText = "产品 / 版本";
        recipeColumn.MinimumWidth = 6;
        recipeColumn.Name = "recipeColumn";
        recipeColumn.ReadOnly = true;
        // 
        // sourceColumn
        // 
        sourceColumn.HeaderText = "来源";
        sourceColumn.MinimumWidth = 6;
        sourceColumn.Name = "sourceColumn";
        sourceColumn.ReadOnly = true;
        // 
        // statusColumn
        // 
        statusColumn.HeaderText = "执行";
        statusColumn.MinimumWidth = 6;
        statusColumn.Name = "statusColumn";
        statusColumn.ReadOnly = true;
        // 
        // verdictColumn
        // 
        verdictColumn.HeaderText = "判定";
        verdictColumn.MinimumWidth = 6;
        verdictColumn.Name = "verdictColumn";
        verdictColumn.ReadOnly = true;
        // 
        // countColumn
        // 
        countColumn.HeaderText = "数量";
        countColumn.MinimumWidth = 6;
        countColumn.Name = "countColumn";
        countColumn.ReadOnly = true;
        // 
        // elapsedColumn
        // 
        elapsedColumn.HeaderText = "耗时(ms)";
        elapsedColumn.MinimumWidth = 6;
        elapsedColumn.Name = "elapsedColumn";
        elapsedColumn.ReadOnly = true;
        // 
        // requestColumn
        // 
        requestColumn.FillWeight = 160F;
        requestColumn.HeaderText = "请求编号";
        requestColumn.MinimumWidth = 6;
        requestColumn.Name = "requestColumn";
        requestColumn.ReadOnly = true;
        // 
        // message
        // 
        message.AutoSize = true;
        message.Dock = DockStyle.Fill;
        message.Font = new Font("Microsoft YaHei UI", 9F);
        message.ForeColor = Color.FromArgb(31, 45, 61);
        message.Location = new Point(0, 740);
        message.Margin = new Padding(0, 0, 0, 10);
        message.Name = "message";
        message.Size = new Size(1075, 20);
        message.TabIndex = 2;
        message.Text = "最近 200 条检测记录。双击可查看对应图像。";
        // 
        // HistoryPage
        // 
        Controls.Add(root);
        Name = "HistoryPage";
        Size = new Size(1075, 770);
        root.ResumeLayout(false);
        root.PerformLayout();
        actions.ResumeLayout(false);
        actions.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        ResumeLayout(false);
    }

    #endregion
}
