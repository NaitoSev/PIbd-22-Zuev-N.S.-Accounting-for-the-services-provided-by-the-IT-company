using System.Globalization;
using ItServiceAccounting.Reports.Builders;
using ItServiceAccounting.Repositories;
using Serilog;

namespace ItServiceAccounting.Reports;

public sealed class DirectoryReport(
    IOrganizationRepository organizations,
    IEmployeeRepository employees,
    IServiceRepository services,
    ILogger logger) : Report(logger)
{
    public void Create(string path, bool includeOrganizations, bool includeEmployees, bool includeServices) =>
        Generate(path, new { includeOrganizations, includeEmployees, includeServices }, target =>
        {
            if (!includeOrganizations && !includeEmployees && !includeServices)
                throw new ArgumentException("Выберите хотя бы один справочник.");

            var builder = new WordBuilder().AddTitle("Справочники IT-компании")
                .AddText($"Дата формирования: {DateTime.Now.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture)}");
            if (includeOrganizations)
            {
                var rows = organizations.ReadOrganizations().OrderBy(x => x.Id)
                    .Select(x => new[] { x.Id.ToString(), x.Name, x.Inn, x.ContactPerson, x.Phone }).ToList();
                builder.AddTitle("Организации")
                    .AddTable(["ID", "Название", "ИНН", "Контактное лицо", "Телефон"], rows, [500, 2400, 1500, 2500, 2200])
                    .AddText($"Всего записей: {rows.Count}");
            }
            if (includeEmployees)
            {
                var rows = employees.ReadEmployees().OrderBy(x => x.Id)
                    .Select(x => new[] { x.Id.ToString(), x.LastName, x.FirstName, x.EmployeePost.ToString() }).ToList();
                builder.AddTitle("Сотрудники")
                    .AddTable(["ID", "Фамилия", "Имя", "Должность"], rows, [600, 2800, 2800, 2900])
                    .AddText($"Всего записей: {rows.Count}");
            }
            if (includeServices)
            {
                var rows = services.ReadServices().OrderBy(x => x.Id)
                    .Select(x => new[] { x.Id.ToString(), x.Name, x.ServiceCategory.ToString(), x.Description }).ToList();
                builder.AddTitle("Услуги")
                    .AddTable(["ID", "Название", "Категория", "Описание"], rows, [500, 2400, 2300, 3900])
                    .AddText($"Всего записей: {rows.Count}");
            }
            builder.Save(target);
        });
}
