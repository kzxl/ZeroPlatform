using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace ZeroUI.Core.Pdf
{
    /// <summary>
    /// Zero-dependency PDF 1.4 writer for simple multipage text documents.
    /// Produces files that <see cref="PdfParser"/> can reopen and that viewers render as plain text.
    /// Complements the in-memory <see cref="PdfDocumentModel"/> viewer/layout types without extra packages.
    /// </summary>
    public static class PdfSimpleWriter
    {
        public const double PageWidthA4 = 595.28;
        public const double PageHeightA4 = 841.89;
        private const double Margin = 40.0;
        private const double LineHeight = 14.0;
        private const double FontSize = 10.0;
        private const double TitleFontSize = 14.0;

        /// <summary>
        /// Writes a multipage PDF containing an optional title followed by text lines.
        /// </summary>
        /// <returns>Number of pages written.</returns>
        public static int WriteTextDocument(
            string filePath,
            string? title,
            IReadOnlyList<string> lines,
            string author = "ZeroUI Grid Exporter")
        {
            if (string.IsNullOrEmpty(filePath))
                throw new ArgumentException("File path cannot be empty.", nameof(filePath));
            if (lines == null)
                throw new ArgumentNullException(nameof(lines));

            using (var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                return WriteTextDocument(stream, title, lines, author);
            }
        }

        /// <summary>
        /// Writes a multipage PDF to the given stream.
        /// </summary>
        public static int WriteTextDocument(
            Stream destination,
            string? title,
            IReadOnlyList<string> lines,
            string author = "ZeroUI Grid Exporter")
        {
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            if (lines == null) throw new ArgumentNullException(nameof(lines));

            var pages = Paginate(title, lines, out bool hasTitleLine);
            WritePdf(destination, title ?? "Grid Export", author, pages, hasTitleLine);
            return pages.Count;
        }

        /// <summary>
        /// Builds a <see cref="PdfDocumentModel"/> mirroring the text layout used by the writer.
        /// Useful for search/layout tests without round-tripping through the binary PDF.
        /// </summary>
        public static PdfDocumentModel BuildDocumentModel(string? title, IReadOnlyList<string> lines)
        {
            if (lines == null) throw new ArgumentNullException(nameof(lines));

            var pages = Paginate(title, lines, out bool hasTitleLine);
            var doc = new PdfDocumentModel
            {
                Title = title ?? "Grid Export",
                Author = "ZeroUI Grid Exporter",
                Subject = "Tabular data export",
                Producer = "ZeroUI PdfSimpleWriter",
                Version = "1.4"
            };

            for (int i = 0; i < pages.Count; i++)
            {
                var pageLines = pages[i];
                var page = new PdfPageModel
                {
                    PageIndex = i,
                    Width = PageWidthA4,
                    Height = PageHeightA4
                };

                double y = Margin;
                for (int li = 0; li < pageLines.Count; li++)
                {
                    string text = pageLines[li];
                    bool isTitle = hasTitleLine && i == 0 && li == 0;
                    double size = isTitle ? TitleFontSize : FontSize;
                    double width = text.Length * (size * 0.5);
                    page.Elements.Add(new PdfVectorElement
                    {
                        ElementType = PdfVectorElementType.Text,
                        X = Margin,
                        Y = y,
                        Width = width,
                        Height = size * 1.3,
                        Text = text,
                        FontSize = size,
                        IsBold = isTitle,
                        TextColor = 0xFF0F172A
                    });
                    page.TextRuns.Add(new PdfTextRun(text, Margin, y, width, size * 1.3, size));
                    y += isTitle ? LineHeight + 6 : LineHeight;
                }

                doc.Pages.Add(page);
            }

            return doc;
        }

        private static List<List<string>> Paginate(string? title, IReadOnlyList<string> lines, out bool hasTitleLine)
        {
            var pages = new List<List<string>>();
            var current = new List<string>();
            double usableHeight = PageHeightA4 - (Margin * 2);
            double used = 0;
            hasTitleLine = !string.IsNullOrEmpty(title);

            if (hasTitleLine)
            {
                current.Add(title!);
                used += LineHeight + 6;
            }

            for (int i = 0; i < lines.Count; i++)
            {
                if (used + LineHeight > usableHeight && current.Count > 0)
                {
                    pages.Add(current);
                    current = new List<string>();
                    used = 0;
                }

                current.Add(lines[i] ?? string.Empty);
                used += LineHeight;
            }

            if (current.Count > 0 || pages.Count == 0)
                pages.Add(current);

            return pages;
        }

        private static void WritePdf(
            Stream destination,
            string title,
            string author,
            List<List<string>> pages,
            bool hasTitleLine)
        {
            var offsets = new List<long>();
            long position = 0;

            void WriteAscii(string text)
            {
                byte[] bytes = Encoding.ASCII.GetBytes(text);
                destination.Write(bytes, 0, bytes.Length);
                position += bytes.Length;
            }

            void WriteRaw(byte[] bytes)
            {
                destination.Write(bytes, 0, bytes.Length);
                position += bytes.Length;
            }

            WriteAscii("%PDF-1.4\n%\xE2\xE3\xCF\xD3\n");

            // 1: Catalog
            offsets.Add(position);
            WriteAscii("1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");

            // 3: Helvetica
            // 4: Helvetica-Bold
            // Pages root is object 2; page/content objects follow fonts.
            int fontRegularId = 3;
            int fontBoldId = 4;
            int firstPageObjId = 5;
            var pageObjIds = new List<int>(pages.Count);
            var contentObjIds = new List<int>(pages.Count);
            for (int i = 0; i < pages.Count; i++)
            {
                pageObjIds.Add(firstPageObjId + (i * 2));
                contentObjIds.Add(firstPageObjId + (i * 2) + 1);
            }

            // 2: Pages root (offsets recorded in order of write)
            offsets.Add(position);
            var kids = new StringBuilder();
            for (int i = 0; i < pageObjIds.Count; i++)
            {
                if (i > 0) kids.Append(' ');
                kids.Append(pageObjIds[i]).Append(" 0 R");
            }
            WriteAscii($"2 0 obj\n<< /Type /Pages /Kids [{kids}] /Count {pages.Count} >>\nendobj\n");

            offsets.Add(position);
            WriteAscii($"{fontRegularId} 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>\nendobj\n");

            offsets.Add(position);
            WriteAscii($"{fontBoldId} 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >>\nendobj\n");

            for (int i = 0; i < pages.Count; i++)
            {
                int pageId = pageObjIds[i];
                int contentId = contentObjIds[i];
                byte[] content = BuildPageContent(pages[i], hasTitleLine && i == 0);

                offsets.Add(position);
                WriteAscii(
                    $"{pageId} 0 obj\n" +
                    $"<< /Type /Page /Parent 2 0 R " +
                    $"/MediaBox [0 0 {F(PageWidthA4)} {F(PageHeightA4)}] " +
                    $"/Contents {contentId} 0 R " +
                    $"/Resources << /Font << /F1 {fontRegularId} 0 R /F2 {fontBoldId} 0 R >> >> >>\n" +
                    "endobj\n");

                offsets.Add(position);
                WriteAscii($"{contentId} 0 obj\n<< /Length {content.Length} >>\nstream\n");
                WriteRaw(content);
                WriteAscii("\nendstream\nendobj\n");
            }

            // Info dictionary
            int infoId = firstPageObjId + (pages.Count * 2);
            offsets.Add(position);
            WriteAscii(
                $"{infoId} 0 obj\n" +
                $"<< /Title ({EscapePdfLiteral(title)}) /Author ({EscapePdfLiteral(author)}) " +
                $"/Producer (ZeroUI PdfSimpleWriter) /Creator (ZeroUI) >>\nendobj\n");

            long xrefPos = position;
            int totalObjects = offsets.Count + 1; // include free object 0
            WriteAscii($"xref\n0 {totalObjects}\n");
            WriteAscii("0000000000 65535 f \n");
            for (int i = 0; i < offsets.Count; i++)
            {
                WriteAscii($"{offsets[i]:D10} 00000 n \n");
            }

            WriteAscii(
                "trailer\n" +
                $"<< /Size {totalObjects} /Root 1 0 R /Info {infoId} 0 R >>\n" +
                "startxref\n" +
                $"{xrefPos}\n" +
                "%%EOF\n");
        }

        private static byte[] BuildPageContent(List<string> pageLines, bool firstLineIsTitle)
        {
            var sb = new StringBuilder(pageLines.Count * 64);
            double yTop = PageHeightA4 - Margin;

            for (int i = 0; i < pageLines.Count; i++)
            {
                bool bold = firstLineIsTitle && i == 0;
                double size = bold ? TitleFontSize : FontSize;
                string font = bold ? "F2" : "F1";
                string text = EscapePdfLiteral(SanitizeForPdf(pageLines[i]));

                sb.Append("BT\n/");
                sb.Append(font).Append(' ').Append(F(size)).Append(" Tf\n");
                sb.Append(F(Margin)).Append(' ').Append(F(yTop)).Append(" Td\n");
                sb.Append('(').Append(text).Append(") Tj\nET\n");

                yTop -= bold ? LineHeight + 6 : LineHeight;
            }

            return Encoding.ASCII.GetBytes(sb.ToString());
        }

        private static string SanitizeForPdf(string? text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;

            var sb = new StringBuilder(text!.Length);
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                // Helvetica WinAnsi-safe printable range; replace others with '?'
                if (ch == '\t')
                    sb.Append(' ');
                else if (ch >= 32 && ch <= 126)
                    sb.Append(ch);
                else if (ch > 126 && ch < 256)
                    sb.Append(ch);
                else
                    sb.Append('?');
            }
            return sb.ToString();
        }

        private static string EscapePdfLiteral(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            return text
                .Replace("\\", "\\\\")
                .Replace("(", "\\(")
                .Replace(")", "\\)");
        }

        private static string F(double value) =>
            value.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
