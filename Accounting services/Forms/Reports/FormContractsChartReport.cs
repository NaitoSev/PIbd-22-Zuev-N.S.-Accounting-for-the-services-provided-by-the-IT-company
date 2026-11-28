using ItServiceAccounting.Reports;

namespace ItServiceAccounting.Forms.Reports;

public sealed class FormContractsChartReport : ReportForm
{
    public FormContractsChartReport(ContractsChartReport report)
        : this(report, new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today }) { }

    private FormContractsChartReport(ContractsChartReport report, DateTimePicker date)
        : base("Диаграмма договоров в PDF", "pdf", path => report.Create(path, date.Value))
    {
        AddField("По состоянию на", date);
        AddField("", new Label
        {
            Text = "Круговая диаграмма сумм договоров по ответственным исполнителям. Учитываются договоры, подписанные по выбранную дату включительно.",
            AutoSize = true, MaximumSize = new Size(390, 0)
        });
    }
}
