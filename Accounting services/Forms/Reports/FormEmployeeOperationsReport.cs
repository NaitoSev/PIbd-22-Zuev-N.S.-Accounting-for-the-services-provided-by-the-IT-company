using ItServiceAccounting.Reports;
using ItServiceAccounting.Repositories;

namespace ItServiceAccounting.Forms.Reports;

public sealed class FormEmployeeOperationsReport : ReportForm
{
    public FormEmployeeOperationsReport(EmployeeOperationsReport report, IEmployeeRepository employees)
        : this(report, employees, new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList },
            new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(1 - DateTime.Today.Day) },
            new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today }) { }

    private FormEmployeeOperationsReport(EmployeeOperationsReport report, IEmployeeRepository repository,
        ComboBox employee, DateTimePicker dateFrom, DateTimePicker dateTo)
        : base("Операции сотрудника в Excel", "xlsx", path =>
        {
            var selected = employee.SelectedItem as EmployeeOption
                ?? throw new InvalidOperationException("Выберите сотрудника. При пустом справочнике сначала добавьте сотрудника.");
            report.Create(path, selected.Id, dateFrom.Value, dateTo.Value);
        })
    {
        employee.DisplayMember = nameof(EmployeeOption.Name);
        employee.DataSource = repository.ReadEmployees()
            .Select(x => new EmployeeOption(x.Id, $"{x.LastName} {x.FirstName} (ID {x.Id})")).ToList();
        AddField("Сотрудник", employee);
        AddField("Начало периода", dateFrom);
        AddField("Окончание периода", dateTo);
        AddField("", new Label { Text = "Договоры и отчёты о работах за период, включая обе даты.", AutoSize = true });
    }

    private sealed record EmployeeOption(int Id, string Name);
}
