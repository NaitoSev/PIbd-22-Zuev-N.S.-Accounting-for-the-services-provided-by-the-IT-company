using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using W = DocumentFormat.OpenXml.Wordprocessing;

namespace ItServiceAccounting.Reports.Builders;

public sealed class WordBuilder
{
    private readonly W.Body _body = new();

    public WordBuilder AddTitle(string text)
    {
        _body.Append(new W.Paragraph(
            new W.ParagraphProperties(new W.KeepNext(), new W.SpacingBetweenLines { Before = "240", After = "160" }),
            new W.Run(new W.RunProperties(new W.Bold(), new W.FontSize { Val = "28" }), new W.Text(text))));
        return this;
    }

    public WordBuilder AddText(string text)
    {
        _body.Append(new W.Paragraph(new W.Run(new W.Text(text) { Space = SpaceProcessingModeValues.Preserve })));
        return this;
    }

    public WordBuilder AddTable(IReadOnlyList<string> headers, IEnumerable<string[]> rows, IReadOnlyList<int> widths)
    {
        if (headers.Count == 0 || headers.Count != widths.Count || widths.Any(x => x <= 0))
            throw new ArgumentException("Число заголовков и положительных ширин должно совпадать.");

        var data = rows.Prepend(headers.ToArray()).ToList();
        if (data.Any(row => row.Length != headers.Count))
            throw new ArgumentException("Число ячеек строки не совпадает с числом колонок.");

        var table = new W.Table(new W.TableProperties(
            new W.TableWidth { Type = W.TableWidthUnitValues.Dxa, Width = widths.Sum().ToString() },
            new W.TableBorders(
                new W.TopBorder { Val = W.BorderValues.Single, Size = 4 },
                new W.LeftBorder { Val = W.BorderValues.Single, Size = 4 },
                new W.BottomBorder { Val = W.BorderValues.Single, Size = 4 },
                new W.RightBorder { Val = W.BorderValues.Single, Size = 4 },
                new W.InsideHorizontalBorder { Val = W.BorderValues.Single, Size = 4 },
                new W.InsideVerticalBorder { Val = W.BorderValues.Single, Size = 4 })),
            new W.TableGrid(widths.Select(width => new W.GridColumn { Width = width.ToString() })));

        table.Append(CreateRow(data.First(), widths, true));
        foreach (var row in data.Skip(1))
            table.Append(CreateRow(row, widths, false));

        _body.Append(table);
        _body.Append(new W.Paragraph());
        return this;
    }

    private static W.TableRow CreateRow(string[] values, IReadOnlyList<int> widths, bool header)
    {
        var row = new W.TableRow();
        if (header)
            row.Append(new W.TableRowProperties(new W.TableHeader()));

        row.Append(values.Select((value, index) =>
        {
            var properties = new W.TableCellProperties(
                new W.TableCellWidth { Type = W.TableWidthUnitValues.Dxa, Width = widths[index].ToString() });
            if (header)
                properties.Append(new W.Shading { Val = W.ShadingPatternValues.Clear, Fill = "E8EEF5" });

            var run = new W.Run(new W.Text(value ?? "") { Space = SpaceProcessingModeValues.Preserve });
            if (header)
                run.PrependChild(new W.RunProperties(new W.Bold()));
            return new W.TableCell(properties, new W.Paragraph(run));
        }));
        return row;
    }

    public void Save(string path)
    {
        using var document = WordprocessingDocument.Create(path, WordprocessingDocumentType.Document);
        var main = document.AddMainDocumentPart();
        _body.Append(new W.SectionProperties(
            new W.PageSize { Width = 11906, Height = 16838 },
            new W.PageMargin { Top = 1134, Bottom = 1134, Left = 1134, Right = 1134 }));
        main.Document = new W.Document(_body);
        main.Document.Save();
    }
}
