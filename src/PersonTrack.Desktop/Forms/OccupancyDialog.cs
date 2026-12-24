using PersonTrack.Core.Models;

namespace PersonTrack.Desktop.Forms;

/// <summary>把区域估算人数人工校正为新值，并保留校正原因与操作记录。</summary>
public sealed class OccupancyDialog : Form
{
    private readonly ApplicationServices services;
    private readonly ComboBox areaCombo = new();
    private readonly NumericUpDown countBox = new();
    private readonly TextBox reasonBox = new();
    private readonly Label infoLabel = new();
    private readonly Button okButton = new();

    public OccupancyDialog(ApplicationServices services, IReadOnlyList<AreaConfig> areas)
    {
        this.services = services;
        Text = "区域人数人工校正";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(460, 280);
        Font = new Font("Microsoft YaHei UI", 9.5f);

        Label area_label = new() { Text = "区域", AutoSize = true, Location = new Point(24, 24) };
        areaCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        areaCombo.Location = new Point(110, 20);
        areaCombo.Width = 300;
        areaCombo.DataSource = areas.ToList();
        areaCombo.DisplayMember = nameof(AreaConfig.AreaName);
        areaCombo.ValueMember = nameof(AreaConfig.AreaId);
        areaCombo.SelectedIndexChanged += async (_, _) => await LoadEstimateAsync();

        infoLabel.AutoSize = false;
        infoLabel.Location = new Point(24, 56);
        infoLabel.Size = new Size(400, 50);
        infoLabel.Text = "正在读取当前估算人数…";

        Label count_label = new() { Text = "校正为", AutoSize = true, Location = new Point(24, 118) };
        countBox.Location = new Point(110, 114);
        countBox.Width = 110;
        countBox.Minimum = 0;
        countBox.Maximum = 100000;

        Label reason_label = new() { Text = "原因", AutoSize = true, Location = new Point(24, 156) };
        reasonBox.Location = new Point(110, 152);
        reasonBox.Width = 300;
        reasonBox.Text = "人工核对";

        okButton.Text = "保存校正";
        okButton.Location = new Point(236, 212);
        okButton.Size = new Size(100, 34);
        okButton.Click += async (_, _) => await SaveAsync();
        Button cancel_button = new() { Text = "取消", Location = new Point(346, 212), Size = new Size(76, 34) };
        cancel_button.Click += (_, _) => Close();

        Controls.AddRange(new Control[] { area_label, areaCombo, infoLabel, count_label, countBox, reason_label, reasonBox, okButton, cancel_button });
        Shown += async (_, _) => await LoadEstimateAsync();
    }

    private async Task LoadEstimateAsync()
    {
        if (areaCombo.SelectedItem is not AreaConfig area) return;
        try
        {
            OccupancyEstimate estimate = await services.Database.GetOccupancyEstimateAsync(area.AreaId);
            infoLabel.Text = "当前估算：" + estimate.EstimatedCount + " 人（基线 " + estimate.BaselineCount
                + " + 进入 " + estimate.EnterCount + " - 离开 " + estimate.ExitCount + "）"
                + (estimate.IsNegative ? "  ⚠ 结果为负，请人工核对。" : "");
            countBox.Value = Math.Clamp(estimate.EstimatedCount, 0, (int)countBox.Maximum);
        }
        catch (Exception exception)
        {
            infoLabel.Text = "读取估算人数失败：" + exception.Message;
        }
    }

    private async Task SaveAsync()
    {
        if (areaCombo.SelectedItem is not AreaConfig area) return;
        try
        {
            OccupancyAdjustment adjustment = await services.Database.AdjustOccupancyAsync(
                area.AreaId, (int)countBox.Value, Environment.UserName, reasonBox.Text.Trim(), DateTimeOffset.Now);
            services.ReportStatus("已校正 " + area.AreaName + " 人数为 " + adjustment.ResultCount);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, "校正失败：" + exception.Message, "PersonTrack", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}

