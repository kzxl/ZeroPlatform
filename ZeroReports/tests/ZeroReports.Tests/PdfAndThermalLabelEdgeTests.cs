using System;
using System.Collections.Generic;
using System.Text;
using Xunit;
using ZeroReports.Barcodes;
using ZeroReports.Data;
using ZeroReports.Engine;
using ZeroReports.Pdf;
using ZeroReports.Thermal;

namespace ZeroReports.Tests;

public class PdfAndThermalLabelEdgeTests
{
    [Fact] public void Code128EncodesValidText() { Assert.NotEmpty(Code128Encoder.Encode("ABC-123").Bars); }
    [Fact] public void Code128HandlesEmptyInput() { Assert.NotEmpty(Code128Encoder.Encode("").Bars); }
    [Fact] public void Ean13PadsShortInput() { Assert.Equal(13,Ean13Encoder.Encode("12345").Text.Length); }
    [Fact] public void Ean13CalculatesKnownCheckDigit() { Assert.Equal(1,Ean13Encoder.CalculateCheckDigit("400638133393")); }
    [Fact] public void QrEncodesNonemptyMatrix() { var q=QrCodeEncoder.Encode("test"); Assert.True(q.Size>0); }
    [Fact] public void QrHandlesEmptyInput() { Assert.True(QrCodeEncoder.Encode("").Size>0); }
    [Fact] public void PdfWriterProducesDocumentMarkers() { using var d=new PdfDocument(); d.AddPage(); var bytes=d.ToByteArray(); var text=Encoding.ASCII.GetString(bytes); Assert.StartsWith("%PDF-",text); Assert.Contains("%%EOF",text); }
    [Fact] public void HtmlExporterEscapesSpecialCharacters() { var report=new Report("<>&\""); Assert.Contains("&lt;",report.ExportToHtml()); }
    [Fact] public void ZplEncoderWrapsLabelCommands() { var z=new ZplEncoder().DrawText(1,2,"x").EndLabel().ToZplString(); Assert.Contains("^XA",z); Assert.Contains("^XZ",z); }
    [Fact] public void TsplEncoderCreatesOutput() { var e=new TsplEncoder(50,60); Assert.NotEmpty(e.ToByteArray()); }
    [Fact] public void Ean13HandlesBoundaryText() { Assert.Equal(13,Ean13Encoder.Encode("abc").Text.Length); }
    [Fact] public void PdfWriterPageCanDrawText() { using var d=new PdfDocument(); d.AddPage().DrawText("edge",10,10); Assert.Contains("edge",Encoding.ASCII.GetString(d.ToByteArray())); }
    [Fact]
    public void AggregateEvaluatorComputesSummaryAndEmptyDataset()
    {
        var ds = ReportDataSource.FromDictionaries(new List<IReadOnlyDictionary<string, object?>>
        {
            new Dictionary<string, object?> { ["amount"] = 10.0 },
            new Dictionary<string, object?> { ["amount"] = 20.0 },
            new Dictionary<string, object?> { ["amount"] = 30.0 },
            new Dictionary<string, object?> { ["amount"] = null }
        });
        var indices = new[] { 0, 1, 2, 3 };
        Assert.Equal(60.0, AggregateEvaluator.Evaluate(ds, indices, AggregateFunction.Sum, "amount"), 5);
        Assert.Equal(20.0, AggregateEvaluator.Evaluate(ds, indices, AggregateFunction.Avg, "amount"), 5);
        Assert.Equal(10.0, AggregateEvaluator.Evaluate(ds, indices, AggregateFunction.Min, "amount"), 5);
        Assert.Equal(30.0, AggregateEvaluator.Evaluate(ds, indices, AggregateFunction.Max, "amount"), 5);
        Assert.Equal(3.0, AggregateEvaluator.Evaluate(ds, indices, AggregateFunction.Count, "amount"), 5);
        Assert.Equal(4.0, AggregateEvaluator.Evaluate(ds, indices, AggregateFunction.Count, "*"), 5);
        Assert.Equal(0.0, AggregateEvaluator.Evaluate(ds, Array.Empty<int>(), AggregateFunction.Sum, "amount"), 5);
        Assert.Equal(0.0, AggregateEvaluator.Evaluate(ds, Array.Empty<int>(), AggregateFunction.Avg, "amount"), 5);
    }
}
