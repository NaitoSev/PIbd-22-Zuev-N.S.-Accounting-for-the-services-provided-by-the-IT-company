using System.Globalization;
using ItServiceAccounting.Reports.Builders;
using ItServiceAccounting.Repositories;
using Serilog;

namespace ItServiceAccounting.Reports;

public sealed class ContractsChartReport(
    IContractRepository contracts,
    IEmployeeRepository employees,
    ILogger logger) : Report(logger)
{
    public void Create(string path, DateTime date) =>
        Generate(path, new { date = date.Date }, target =>
        {
            var culture = CultureInfo.GetCultureInfo("ru-RU");
            var employeeNames = employees.ReadEmployees().ToDictionary(x => x.Id, x => $"{x.LastName} {x.FirstName}");
            var groups = contracts.ReadContracts()
                .Where(x => x.SigningDate.Date <= date.Date)
                .GroupBy(x => x.EmployeeId)
                .Select(group => new
                {
                    Name = employeeNames[group.Key],
                    Amount = group.Sum(x => x.TotalAmount),
                    Count = group.Count()
                })
                .OrderByDescending(x => x.Amount).ThenBy(x => x.Name).ToList();
            var builder = new PdfBuilder().AddTitle("Договоры по ответственным")
                .AddText($"По состоянию на {date:dd.MM.yyyy}")
                .AddText("Распределение сумм всех договоров, подписанных по выбранную дату включительно.");
            var positive = groups.Where(x => x.Amount > 0).ToList();
            if (groups.Any(x => x.Amount < 0))
                throw new InvalidOperationException("В договорах обнаружены отрицательные суммы. Исправьте их перед построением диаграммы.");

            if (positive.Count > 0)
            {
                builder.AddPieChart(positive.Select(x => (x.Name, x.Amount)).ToList());
                var total = positive.Sum(x => x.Amount);
                foreach (var group in groups)
                    builder.AddText($"{group.Name}: {group.Amount.ToString("N2", culture)} руб. " +
                        $"({(group.Amount / total).ToString("P1", culture)}), договоров: {group.Count}");
            }
            else
            {
                builder.AddText("Нет договоров с положительной суммой для построения диаграммы.");
            }
            builder.AddText($"Итого: {groups.Sum(x => x.Amount).ToString("N2", culture)} руб.; договоров: {groups.Sum(x => x.Count)}.");
            builder.Save(target);
        });
}
