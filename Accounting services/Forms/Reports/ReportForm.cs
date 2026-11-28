namespace ItServiceAccounting.Forms.Reports;

public abstract class ReportForm : Form
{
    protected readonly TableLayoutPanel Fields = new()
    {
        Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(16), AutoScroll = true
    };

    protected ReportForm(string title, string extension, Action<string> generate)
    {
        Text = title;
        ClientSize = new Size(640, 300);
        MinimumSize = new Size(580, 330);
        StartPosition = FormStartPosition.CenterParent;
        Fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 175));
        Fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom, Height = 56, Padding = new Padding(12), FlowDirection = FlowDirection.RightToLeft
        };
        var save = new Button { Text = "Сохранить отчёт", AutoSize = true };
        var cancel = new Button { Text = "Закрыть", AutoSize = true, DialogResult = DialogResult.Cancel };
        buttons.Controls.Add(save);
        buttons.Controls.Add(cancel);
        Controls.Add(Fields);
        Controls.Add(buttons);
        AcceptButton = save;
        CancelButton = cancel;
        save.Click += (_, _) =>
        {
            using var dialog = new SaveFileDialog
            {
                Filter = $"{extension.ToUpperInvariant()} (*.{extension})|*.{extension}",
                DefaultExt = extension, AddExtension = true, OverwritePrompt = true,
                FileName = $"Отчёт_{DateTime.Now:yyyyMMdd_HHmmss}.{extension}"
            };
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;
            try
            {
                generate(dialog.FileName);
                MessageBox.Show(this, $"Отчёт сохранён.\n{dialog.FileName}", "Отчёт", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Ошибка формирования отчёта", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        };
    }

    protected void AddField(string label, Control control)
    {
        var row = Fields.RowCount++;
        Fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Fields.Controls.Add(new Label { Text = label, AutoSize = true, Margin = new Padding(3, 9, 3, 9) }, 0, row);
        control.Dock = DockStyle.Top;
        control.Margin = new Padding(3, 5, 3, 5);
        Fields.Controls.Add(control, 1, row);
    }
}
