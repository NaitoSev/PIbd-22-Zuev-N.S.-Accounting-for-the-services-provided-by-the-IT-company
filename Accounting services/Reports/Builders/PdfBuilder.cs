using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Shapes.Charts;
using MigraDoc.Rendering;

namespace ItServiceAccounting.Reports.Builders;

public sealed class PdfBuilder
{
    private readonly Document _document = new();
    private readonly Section _section;

    public PdfBuilder()
    {
        _document.Styles["Normal"]!.Font.Name = "Arial";
        _document.Styles["Normal"]!.Font.Size = 11;
        _section = _document.AddSection();
        _section.PageSetup.PageFormat = PageFormat.A4;
        _section.PageSetup.LeftMargin = Unit.FromCentimeter(2);
        _section.PageSetup.RightMargin = Unit.FromCentimeter(2);
    }

    public PdfBuilder AddTitle(string text)
    {
        var paragraph = _section.AddParagraph(text);
        paragraph.Format.Font.Size = 17;
        paragraph.Format.Font.Bold = true;
        paragraph.Format.SpaceAfter = Unit.FromCentimeter(0.5);
        return this;
    }

    public PdfBuilder AddText(string text)
    {
        var paragraph = _section.AddParagraph(text);
        paragraph.Format.SpaceAfter = Unit.FromCentimeter(0.3);
        return this;
    }

    public PdfBuilder AddPieChart(IReadOnlyList<(string Label, decimal Value)> values)
    {
        if (values.Count == 0 || values.Any(x => x.Value <= 0))
            throw new ArgumentException("Для круговой диаграммы нужны положительные значения.");

        var chart = _section.AddChart(ChartType.Pie2D);
        chart.Width = Unit.FromCentimeter(17);
        chart.Height = Unit.FromCentimeter(10);
        var series = chart.SeriesCollection.AddSeries();
        series.HasDataLabel = true;
        series.DataLabel.Type = DataLabelType.Percent;
        series.DataLabel.Position = DataLabelPosition.Center;
        series.DataLabel.Font.Size = 10;
        var colors = new[] { Colors.SteelBlue, Colors.Orange, Colors.SeaGreen, Colors.MediumPurple, Colors.IndianRed, Colors.Teal };
        foreach (var (item, i) in values.Select((item, i) => (item, i)))
            series.Add((double)item.Value).FillFormat.Color = colors[i % colors.Length];
        chart.XValues.AddXSeries().Add(values.Select(x => x.Label).ToArray());
        chart.BottomArea.AddLegend().Format.Font.Size = 9;
        return this;
    }

    public void Save(string path)
    {
        var renderer = new PdfDocumentRenderer { Document = _document };
        renderer.RenderDocument();
        renderer.PdfDocument.Save(path);
    }
}
