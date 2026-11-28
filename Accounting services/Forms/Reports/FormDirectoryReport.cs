using ItServiceAccounting.Reports;

namespace ItServiceAccounting.Forms.Reports;

public sealed class FormDirectoryReport : ReportForm
{
    public FormDirectoryReport(DirectoryReport report) : this(report,
        new CheckBox { Text = "Организации", Checked = true, AutoSize = true },
        new CheckBox { Text = "Сотрудники", Checked = true, AutoSize = true },
        new CheckBox { Text = "Услуги", Checked = true, AutoSize = true }) { }

    private FormDirectoryReport(DirectoryReport report, CheckBox organizations, CheckBox employees, CheckBox services)
        : base("Справочники в Word", "docx",
            path => report.Create(path, organizations.Checked, employees.Checked, services.Checked))
    {
        AddField("Включить в документ", organizations);
        AddField("", employees);
        AddField("", services);
    }
}
