using System.Globalization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using S = DocumentFormat.OpenXml.Spreadsheet;

namespace ItServiceAccounting.Reports.Builders;

public sealed class ExcelBuilder
{
    private readonly S.SheetData _data = new();
    private readonly S.MergeCells _merges = new();
    private readonly S.Columns _columns = new();
    private uint _rowIndex;

    public ExcelBuilder AddTitle(string text, int columnCount)
    {
        AddLine([text], 3);
        if (columnCount > 1)
            _merges.Append(new S.MergeCell { Reference = $"A{_rowIndex}:{ColumnName(columnCount - 1)}{_rowIndex}" });
        return this;
    }

    public ExcelBuilder AddText(string text, int columnCount)
    {
        AddLine([text], 0);
        if (columnCount > 1)
            _merges.Append(new S.MergeCell { Reference = $"A{_rowIndex}:{ColumnName(columnCount - 1)}{_rowIndex}" });
        return this;
    }

    public ExcelBuilder AddTable(string[] headers, IEnumerable<object?[]> rows, double[] widths, object?[] totals)
    {
        if (headers.Length == 0 || widths.Length != headers.Length || totals.Length != headers.Length
            || widths.Any(x => !double.IsFinite(x) || x <= 0 || x > 255))
            throw new ArgumentException("Проверьте количество и ширину колонок таблицы.");

        var data = rows.ToList();
        if (data.Any(row => row.Length != headers.Length))
            throw new ArgumentException("Число ячеек строки не совпадает с числом колонок.");

        _columns.RemoveAllChildren();
        _columns.Append(widths.Select((width, i) => new S.Column
        {
            Min = (uint)i + 1, Max = (uint)i + 1, Width = width, CustomWidth = true
        }));
        AddLine(headers.Cast<object?>().ToArray(), 2);
        foreach (var row in data)
            AddLine(row, 1);
        AddLine(totals, 2);
        return this;
    }

    private void AddLine(object?[] values, uint style)
    {
        var row = new S.Row { RowIndex = ++_rowIndex };
        row.Append(values.Select((value, column) =>
        {
            var cell = new S.Cell { CellReference = $"{ColumnName(column)}{_rowIndex}", StyleIndex = style };
            if (value is decimal or double or int or long)
            {
                cell.DataType = S.CellValues.Number;
                cell.CellValue = new S.CellValue(Convert.ToString(value, CultureInfo.InvariantCulture)!);
            }
            else
            {
                cell.DataType = S.CellValues.InlineString;
                cell.InlineString = new S.InlineString(new S.Text(value?.ToString() ?? "")
                {
                    Space = SpaceProcessingModeValues.Preserve
                });
            }
            return cell;
        }));
        _data.Append(row);
    }

    private static string ColumnName(int index)
    {
        var name = "";
        for (var n = index + 1; n > 0; n = (n - 1) / 26)
            name = (char)('A' + (n - 1) % 26) + name;
        return name;
    }

    public void Save(string path)
    {
        using var document = SpreadsheetDocument.Create(path, SpreadsheetDocumentType.Workbook);
        var workbook = document.AddWorkbookPart();
        workbook.Workbook = new S.Workbook();
        var styles = workbook.AddNewPart<WorkbookStylesPart>();
        styles.Stylesheet = CreateStyles();
        styles.Stylesheet.Save();

        var sheet = workbook.AddNewPart<WorksheetPart>();
        sheet.Worksheet = new S.Worksheet(
            new S.SheetViews(new S.SheetView { WorkbookViewId = 0 }),
            new S.SheetFormatProperties { DefaultRowHeight = 30 }, _columns, _data);
        if (_merges.HasChildren)
            sheet.Worksheet.Append(_merges);
        sheet.Worksheet.Append(new S.PageSetup { Orientation = S.OrientationValues.Landscape, PaperSize = 9 });
        workbook.Workbook.Append(new S.Sheets(new S.Sheet
        {
            Id = workbook.GetIdOfPart(sheet), SheetId = 1, Name = "Операции сотрудника"
        }));
        sheet.Worksheet.Save();
        workbook.Workbook.Save();
    }

    private static S.Stylesheet CreateStyles() => new(
        new S.Fonts(
            new S.Font(new S.FontSize { Val = 11 }, new S.FontName { Val = "Calibri" }),
            new S.Font(new S.Bold(), new S.FontSize { Val = 11 }, new S.FontName { Val = "Calibri" }),
            new S.Font(new S.Bold(), new S.FontSize { Val = 16 }, new S.FontName { Val = "Calibri" })) { Count = 3 },
        new S.Fills(
            new S.Fill(new S.PatternFill { PatternType = S.PatternValues.None }),
            new S.Fill(new S.PatternFill { PatternType = S.PatternValues.Gray125 }),
            new S.Fill(new S.PatternFill(new S.ForegroundColor { Rgb = "FFE8EEF5" },
                new S.BackgroundColor { Indexed = 64 }) { PatternType = S.PatternValues.Solid })) { Count = 3 },
        new S.Borders(new S.Border(), new S.Border(
            new S.LeftBorder { Style = S.BorderStyleValues.Thin },
            new S.RightBorder { Style = S.BorderStyleValues.Thin },
            new S.TopBorder { Style = S.BorderStyleValues.Thin },
            new S.BottomBorder { Style = S.BorderStyleValues.Thin },
            new S.DiagonalBorder())) { Count = 2 },
        new S.CellStyleFormats(new S.CellFormat()) { Count = 1 },
        new S.CellFormats(
            new S.CellFormat { FontId = 0 },
            new S.CellFormat(new S.Alignment { WrapText = true, Vertical = S.VerticalAlignmentValues.Center })
                { FontId = 0, BorderId = 1, ApplyBorder = true, ApplyAlignment = true },
            new S.CellFormat(new S.Alignment { WrapText = true, Vertical = S.VerticalAlignmentValues.Center })
                { FontId = 1, BorderId = 1, FillId = 2, ApplyFont = true, ApplyBorder = true, ApplyFill = true, ApplyAlignment = true },
            new S.CellFormat { FontId = 2, ApplyFont = true }) { Count = 4 },
        new S.CellStyles(new S.CellStyle { Name = "Normal", FormatId = 0, BuiltinId = 0 }) { Count = 1 });
}
