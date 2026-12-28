using System;
using System.Text;
using Xunit;
using ZeroReports.Barcodes;
using ZeroReports.Pdf;
using ZeroReports.Thermal;

namespace ZeroReports.Tests;

public class PdfAndThermalLabelEdgeTests
{
    [Fact] public void Code128EncodesValidText() { Assert.NotEmpty(Code128Encoder.Encode("ABC-123").Bars); }
    [Fact] public void Code128HandlesEmptyInput() { Assert.NotEmpty(Code128Encoder.Encode("").Bars); }
    [Fact] public void Ean13PadsShortInput() { Assert.Equal(13,Ean13Encoder.Encode("12345").Text.Length); }
    [Fact] public void Ean13CalculatesKnownCheckDigit() { Assert.Equal(1,Ean13Encoder.CalculateCheckDigit("400638133393")); }
    [Fact] public void QrEncodesNonemptyMatrix() { var q=QrCodeEncoder.Encode("test"); Assert.True(q.Width>0 && q.Height>0); }
    [Fact] public void QrHandlesEmptyInput() { Assert.True(QrCodeEncoder.Encode("").Width>0); }
    [Fact] public void PdfWriterProducesDocumentMarkers() { using var d=new PdfDocument(); d.AddPage(); var bytes=d.ToByteArray(); var text=Encoding.ASCII.GetString(bytes); Assert.StartsWith("%PDF-",text); Assert.Contains("%%EOF",text); }
    [Fact] public void HtmlExporterEscapesSpecialCharacters() { var report=new Report("<>&\""); Assert.Contains("&lt;",report.ExportToHtml()); }
    [Fact] public void ZplEncoderWrapsLabelCommands() { var z=new ZplEncoder().DrawText(1,2,"x").EndLabel().ToZplString(); Assert.Contains("^XA",z); Assert.Contains("^XZ",z); }
    [Fact] public void TsplEncoderCreatesOutput() { var e=new TsplEncoder(50,60); Assert.NotEmpty(e.ToByteArray()); }
    [Fact] public void Ean13HandlesBoundaryText() { Assert.Equal(13,Ean13Encoder.Encode("abc").Text.Length); }
    [Fact] public void PdfWriterPageCanDrawText() { using var d=new PdfDocument(); d.AddPage().DrawText("edge",10,10); Assert.Contains("edge",Encoding.ASCII.GetString(d.ToByteArray())); }
}
