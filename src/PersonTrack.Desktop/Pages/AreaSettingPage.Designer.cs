#nullable enable
using PersonTrack.Desktop.Controls;

namespace PersonTrack.Desktop.Pages;

partial class AreaSettingPage
{
    private System.ComponentModel.IContainer? components;
    private TableLayoutPanel layout = null!;
    private FlowLayoutPanel toolbar = null!;
    private Label cameraLabel = null!;
    private ComboBox cameraCombo = null!;
    private Button loadFrameButton = null!;
    private Button rectangleButton = null!;
    private Button polygonButton = null!;
    private Button singleLineButton = null!;
    private Button doubleLineButton = null!;
    private Button deleteButton = null!;
    private Button saveButton = null!;
    private TableLayoutPanel body = null!;
    private VideoCanvas canvas = null!;
    private TableLayoutPanel sideLayout = null!;
    private Label shapesTitle = null!;
    private ListBox shapeList = null!;
    private TableLayoutPanel propertyPanel = null!;
    private Label nameLabel = null!;
    private TextBox nameBox = null!;
    private Label timeoutLabel = null!;
    private NumericUpDown timeoutBox = null!;
    private CheckBox reversedCheck = null!;
    private Label hintLabel = null!;
    private Label statusLabel = null!;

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
        cameraLabel = new Label();
        cameraCombo = new ComboBox();
        loadFrameButton = new Button();
        rectangleButton = new Button();
        polygonButton = new Button();
        singleLineButton = new Button();
        doubleLineButton = new Button();
        deleteButton = new Button();
        saveButton = new Button();
        body = new TableLayoutPanel();
        canvas = new VideoCanvas();
        sideLayout = new TableLayoutPanel();
        shapesTitle = new Label();
        shapeList = new ListBox();
        propertyPanel = new TableLayoutPanel();
        nameLabel = new Label();
        nameBox = new TextBox();
        timeoutLabel = new Label();
        timeoutBox = new NumericUpDown();
        reversedCheck = new CheckBox();
        hintLabel = new Label();
        statusLabel = new Label();
        layout.SuspendLayout();
        toolbar.SuspendLayout();
        body.SuspendLayout();
        sideLayout.SuspendLayout();
        propertyPanel.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)timeoutBox).BeginInit();
        SuspendLayout();

        layout.Dock = DockStyle.Fill;
        layout.ColumnCount = 1;
        layout.RowCount = 2;
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.Controls.Add(toolbar, 0, 0);
        layout.Controls.Add(body, 0, 1);

        toolbar.Dock = DockStyle.Fill;
        toolbar.WrapContents = true;
        cameraLabel.AutoSize = true;
        cameraLabel.Text = "摄像头";
        cameraLabel.Margin = new Padding(0, 9, 4, 0);
        cameraCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        cameraCombo.Width = 130;
        cameraCombo.Margin = new Padding(0, 5, 12, 4);
        Button[] all_buttons = { loadFrameButton, rectangleButton, polygonButton, singleLineButton, doubleLineButton, deleteButton, saveButton };
        foreach (Button button in all_buttons)
        {
            button.AutoSize = true;
            button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            button.MinimumSize = new Size(80, 32);
            button.Padding = new Padding(8, 2, 8, 2);
            button.FlatStyle = FlatStyle.Flat;
            button.Cursor = Cursors.Hand;
            button.BackColor = Color.White;
            button.ForeColor = UiStyle.Text;
            button.Margin = new Padding(0, 4, 6, 4);
            button.UseVisualStyleBackColor = false;
            button.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        }
        saveButton.BackColor = UiStyle.Accent;
        saveButton.ForeColor = Color.White;
        loadFrameButton.Text = "载入参考帧";
        rectangleButton.Text = "矩形区域";
        polygonButton.Text = "多边形区域";
        singleLineButton.Text = "单线";
        doubleLineButton.Text = "双线";
        deleteButton.Text = "删除选中";
        saveButton.Text = "保存全部";
        toolbar.Controls.Add(cameraLabel);
        toolbar.Controls.Add(cameraCombo);
        toolbar.Controls.Add(loadFrameButton);
        toolbar.Controls.Add(rectangleButton);
        toolbar.Controls.Add(polygonButton);
        toolbar.Controls.Add(singleLineButton);
        toolbar.Controls.Add(doubleLineButton);
        toolbar.Controls.Add(deleteButton);
        toolbar.Controls.Add(saveButton);

        body.Dock = DockStyle.Fill;
        body.ColumnCount = 2;
        body.RowCount = 1;
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 300F));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        body.Controls.Add(canvas, 0, 0);
        body.Controls.Add(sideLayout, 1, 0);
        canvas.Dock = DockStyle.Fill;
        canvas.Margin = new Padding(0, 0, 8, 0);

        sideLayout.Dock = DockStyle.Fill;
        sideLayout.ColumnCount = 1;
        sideLayout.RowCount = 5;
        sideLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        sideLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
        sideLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 42F));
        sideLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 126F));
        sideLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 100F));
        sideLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 58F));
        sideLayout.Controls.Add(shapesTitle, 0, 0);
        sideLayout.Controls.Add(shapeList, 0, 1);
        sideLayout.Controls.Add(propertyPanel, 0, 2);
        sideLayout.Controls.Add(hintLabel, 0, 3);
        sideLayout.Controls.Add(statusLabel, 0, 4);
        shapesTitle.Dock = DockStyle.Fill;
        shapesTitle.Text = "区域与计数线（点击列表可编辑）";
        shapesTitle.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        shapesTitle.TextAlign = ContentAlignment.MiddleLeft;
        shapeList.Dock = DockStyle.Fill;
        shapeList.IntegralHeight = false;
        propertyPanel.Dock = DockStyle.Fill;
        propertyPanel.ColumnCount = 2;
        propertyPanel.RowCount = 3;
        propertyPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 76F));
        propertyPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        propertyPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
        propertyPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
        propertyPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
        propertyPanel.Controls.Add(nameLabel, 0, 0);
        propertyPanel.Controls.Add(nameBox, 1, 0);
        propertyPanel.Controls.Add(timeoutLabel, 0, 1);
        propertyPanel.Controls.Add(timeoutBox, 1, 1);
        propertyPanel.Controls.Add(reversedCheck, 0, 2);
        propertyPanel.SetColumnSpan(reversedCheck, 2);
        nameLabel.Text = "名称";
        nameLabel.TextAlign = ContentAlignment.MiddleLeft;
        nameLabel.Dock = DockStyle.Fill;
        nameBox.Dock = DockStyle.Fill;
        timeoutLabel.Text = "超时(ms)";
        timeoutLabel.TextAlign = ContentAlignment.MiddleLeft;
        timeoutLabel.Dock = DockStyle.Fill;
        timeoutBox.Dock = DockStyle.Fill;
        timeoutBox.Minimum = 100;
        timeoutBox.Maximum = 60000;
        timeoutBox.Increment = 500;
        timeoutBox.Value = 5000;
        reversedCheck.Text = "反转进入 / 离开方向";
        reversedCheck.AutoSize = true;
        hintLabel.Dock = DockStyle.Fill;
        hintLabel.ForeColor = Color.FromArgb(93, 111, 130);
        hintLabel.Text = "绘制说明：矩形按住拖动；多边形单击加点，双击或右键完成；单线点两点；双线先内后外共四点。\r\n方向：单线默认从 A→B 的左侧进入；双线默认从外线到内线为进入，可勾选反转。\r\n选中后可拖动顶点或整体平移。保存前请填写名称。";
        statusLabel.Dock = DockStyle.Fill;
        statusLabel.ForeColor = Color.FromArgb(93, 111, 130);
        statusLabel.Text = "就绪：请载入参考帧后绘制区域或计数线。";

        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Microsoft YaHei UI", 9.5F);
        Controls.Add(layout);
        layout.ResumeLayout(false);
        toolbar.ResumeLayout(false);
        body.ResumeLayout(false);
        sideLayout.ResumeLayout(false);
        propertyPanel.ResumeLayout(false);
        propertyPanel.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)timeoutBox).EndInit();
        ResumeLayout(false);
    }

    #endregion
}

