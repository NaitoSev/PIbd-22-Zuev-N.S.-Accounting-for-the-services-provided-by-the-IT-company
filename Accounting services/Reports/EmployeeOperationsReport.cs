using ItServiceAccounting.Reports.Builders;
using ItServiceAccounting.Repositories;
using Serilog;

namespace ItServiceAccounting.Reports;

public sealed class EmployeeOperationsReport(
    IEmployeeRepository employees,
    IOrganizationRepository organizations,
    IContractRepository contracts,
    IWorkReportRepository reports,
    ILogger logger) : Report(logger)
{
    public void Create(string path, int employeeId, DateTime dateFrom, DateTime dateTo) =>
        Generate(path, new { employeeId, dateFrom, dateTo }, target =>
        {
            var firstDay = dateFrom.Date;
            var lastDay = dateTo.Date;
            if (firstDay > lastDay)
                throw new ArgumentException("Начало периода должно быть не позже окончания.");

            var employee = employees.ReadEmployeeById(employeeId);
            // Work reports in the period may refer to contracts signed before it.
            var allContracts = contracts.ReadContracts().ToDictionary(x => x.Id);
            var organizationNames = organizations.ReadOrganizations().ToDictionary(x => x.Id, x => x.Name);
            var contractRows = allContracts.Values
                .Where(x => x.EmployeeId == employeeId && x.SigningDate.Date >= firstDay && x.SigningDate.Date <= lastDay)
                .Select(x => new OperationRow(x.SigningDate, "Договор", x.Number, organizationNames[x.OrganizationId],
                    x.TotalAmount, null, null, ""));
            var reportRows = reports.ReadWorkReports(employeeId: employeeId)
                .Where(x => x.ReportDate.Date >= firstDay && x.ReportDate.Date <= lastDay)
                .Select(x => new OperationRow(x.ReportDate, "Отчёт о работах", allContracts[x.ContractId].Number,
                    organizationNames[allContracts[x.ContractId].OrganizationId], null, x.Id, x.CompletionPercent, x.Description));
            var rows = contractRows.Concat(reportRows).OrderBy(x => x.Date).ThenBy(x => x.Kind).ThenBy(x => x.ReportId).ToList();

            var builder = new ExcelBuilder()
                .AddTitle("Операции сотрудника", 8)
                .AddText($"Сотрудник: {employee.LastName} {employee.FirstName} (ID {employee.Id})", 8)
                .AddText($"Период: {firstDay:dd.MM.yyyy} - {lastDay:dd.MM.yyyy}, обе даты включительно", 8)
                .AddText("Сумма относится к договорам; процент выполнения относится к отдельному отчёту о работах.", 8);
            builder.AddTable(
                ["Дата", "Операция", "Договор", "Организация", "Сумма договора, руб.", "ID отчёта", "Выполнение, %", "Описание"],
                rows.Select(x => new object?[] { x.Date.ToString("dd.MM.yyyy HH:mm"), x.Kind, x.ContractNumber,
                    x.Organization, x.Amount, x.ReportId, x.Percent, x.Description }),
                [22, 22, 20, 28, 22, 14, 18, 45],
                ["Итого", $"Договоров: {rows.Count(x => x.Amount.HasValue)}", null, null,
                    rows.Sum(x => x.Amount ?? 0), $"Отчётов: {rows.Count(x => x.ReportId.HasValue)}", null, null]);
            builder.Save(target);
        });

    private sealed record OperationRow(DateTime Date, string Kind, string ContractNumber, string Organization,
        decimal? Amount, int? ReportId, int? Percent, string Description);
}
