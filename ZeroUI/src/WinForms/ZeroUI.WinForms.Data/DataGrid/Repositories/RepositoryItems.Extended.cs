using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using ZeroUI.Core.Common;
using ZeroUI.WinForms.Editors;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.DataGrid.Repositories
{
    /// <summary>
    /// Display-oriented progress repository item. Formats cell text as a percentage;
    /// in-place editor is a <see cref="ZProgressBar"/> (or optionally a <see cref="TrackBar"/>).
    /// </summary>
    public class RepositoryItemProgressBar : IRepositoryItemWinForms
    {
        public string EditorTypeName => "ProgressBar";
        public int Minimum { get; set; } = 0;
        public int Maximum { get; set; } = 100;
        public bool ShowPercentage { get; set; } = true;
        public bool UseTrackBarEditor { get; set; }

        public Control CreateInPlaceEditor()
        {
            if (UseTrackBarEditor)
            {
                return new TrackBar
                {
                    Minimum = Minimum,
                    Maximum = Math.Max(Minimum + 1, Maximum),
                    TickStyle = TickStyle.None
                };
            }

            return new ZProgressBar
            {
                Minimum = Minimum,
                Maximum = Math.Max(Minimum + 1, Maximum),
                ShowPercentage = ShowPercentage
            };
        }

        public string FormatValue(object? rawValue)
        {
            if (!TryToDouble(rawValue, out double value))
                return string.Empty;

            double range = Maximum - Minimum;
            double pct = range <= 0 ? 0 : ((value - Minimum) / range) * 100.0;
            pct = Math.Max(0, Math.Min(100, pct));
            return ShowPercentage
                ? pct.ToString("0", CultureInfo.CurrentCulture) + "%"
                : value.ToString(CultureInfo.CurrentCulture);
        }

        public bool ParseEditValue(ReadOnlySpan<char> text, out object? parsedValue)
        {
            string s = text.Trim().ToString().TrimEnd('%');
            if (int.TryParse(s, NumberStyles.Integer, CultureInfo.CurrentCulture, out int i))
            {
                parsedValue = Math.Max(Minimum, Math.Min(Maximum, i));
                return true;
            }
            if (double.TryParse(s, NumberStyles.Any, CultureInfo.CurrentCulture, out double d))
            {
                parsedValue = (int)Math.Round(Math.Max(Minimum, Math.Min(Maximum, d)));
                return true;
            }
            parsedValue = null;
            return false;
        }

        private static bool TryToDouble(object? rawValue, out double value)
        {
            value = 0;
            if (rawValue == null) return false;
            if (rawValue is byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal)
            {
                value = Convert.ToDouble(rawValue, CultureInfo.InvariantCulture);
                return true;
            }
            return double.TryParse(rawValue.ToString(), NumberStyles.Any, CultureInfo.CurrentCulture, out value);
        }
    }

    /// <summary>
    /// In-place button-edit repository item (text + embedded action buttons).
    /// </summary>
    public class RepositoryItemButtonEdit : IRepositoryItemWinForms
    {
        public string EditorTypeName => "ButtonEdit";
        public string? NullText { get; set; }
        public string FileFilter { get; set; } = "All Files (*.*)|*.*";
        public string DialogTitle { get; set; } = "Select File";

        public Control CreateInPlaceEditor()
        {
            return new ZButtonEdit
            {
                FileFilter = FileFilter,
                DialogTitle = DialogTitle
            };
        }

        public string FormatValue(object? rawValue)
        {
            if (rawValue == null) return NullText ?? string.Empty;
            return rawValue.ToString() ?? string.Empty;
        }

        public bool ParseEditValue(ReadOnlySpan<char> text, out object? parsedValue)
        {
            parsedValue = text.ToString();
            return true;
        }
    }

    /// <summary>
    /// In-place multi-line memo repository item.
    /// </summary>
    public class RepositoryItemMemoEdit : IRepositoryItemWinForms
    {
        public string EditorTypeName => "MemoEdit";
        public string? NullText { get; set; }
        public int MaxDisplayLines { get; set; } = 2;

        public Control CreateInPlaceEditor()
        {
            return new ZMemoEdit();
        }

        public string FormatValue(object? rawValue)
        {
            if (rawValue == null) return NullText ?? string.Empty;
            string text = rawValue.ToString() ?? string.Empty;
            if (MaxDisplayLines <= 0) return text;

            string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            if (lines.Length <= MaxDisplayLines) return text;
            return string.Join(Environment.NewLine, lines.Take(MaxDisplayLines)) + "…";
        }

        public bool ParseEditValue(ReadOnlySpan<char> text, out object? parsedValue)
        {
            parsedValue = text.ToString();
            return true;
        }
    }

    /// <summary>
    /// Image + text combo box item for <see cref="RepositoryItemImageComboBox"/>.
    /// </summary>
    public sealed class ImageComboBoxItem
    {
        public ImageComboBoxItem() { }

        public ImageComboBoxItem(string text, object? value = null, Image? image = null)
        {
            Text = text;
            Value = value ?? text;
            Image = image;
        }

        public string Text { get; set; } = string.Empty;
        public object? Value { get; set; }
        public Image? Image { get; set; }

        public override string ToString() => Text;
    }

    /// <summary>
    /// In-place image combo repository item (display text + optional glyph).
    /// </summary>
    public class RepositoryItemImageComboBox : IRepositoryItemWinForms
    {
        public string EditorTypeName => "ImageComboBox";
        public List<ImageComboBoxItem> Items { get; } = new List<ImageComboBoxItem>();
        public string? NullText { get; set; }

        public Control CreateInPlaceEditor()
        {
            var cb = new ZComboBox
            {
                DropDownStyle = ZeroComboBoxStyle.DropDownList
            };
            for (int i = 0; i < Items.Count; i++)
            {
                cb.Items.Add(Items[i]);
            }
            return cb;
        }

        public string FormatValue(object? rawValue)
        {
            if (rawValue == null) return NullText ?? string.Empty;
            string raw = rawValue.ToString() ?? string.Empty;
            var found = Items.Find(x =>
                string.Equals(x.Text, raw, StringComparison.OrdinalIgnoreCase) ||
                (x.Value != null && string.Equals(x.Value.ToString(), raw, StringComparison.OrdinalIgnoreCase)));
            return found?.Text ?? raw;
        }

        public bool ParseEditValue(ReadOnlySpan<char> text, out object? parsedValue)
        {
            string str = text.ToString();
            var found = Items.Find(x =>
                string.Equals(x.Text, str, StringComparison.OrdinalIgnoreCase) ||
                (x.Value != null && string.Equals(x.Value.ToString(), str, StringComparison.OrdinalIgnoreCase)));
            parsedValue = found?.Value ?? str;
            return true;
        }
    }

    /// <summary>
    /// Sparkline repository marker. Cell painting continues to use
    /// <see cref="ZeroUI.Core.Data.ZeroColumn.Sparkline"/> when set; this item
    /// formats a compact series summary and provides a read-only in-place stub.
    /// </summary>
    public class RepositoryItemSparkline : IRepositoryItemWinForms
    {
        public string EditorTypeName => "Sparkline";
        public SparklineType Sparkline { get; set; } = SparklineType.Line;
        public string SeriesSeparator { get; set; } = ",";

        public Control CreateInPlaceEditor()
        {
            // Display-oriented: in-place editing of sparklines is not interactive.
            return new Label
            {
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = ZeroTheme.Colors.Surface,
                ForeColor = ZeroTheme.Colors.TextSecondary,
                Padding = new Padding(2, 0, 2, 0)
            };
        }

        public string FormatValue(object? rawValue)
        {
            if (rawValue == null) return string.Empty;
            if (rawValue is float[] fArr) return FormatSeries(fArr);
            if (rawValue is double[] dArr) return FormatSeries(dArr.Select(d => (float)d));
            if (rawValue is IEnumerable<float> fEnum) return FormatSeries(fEnum);
            if (rawValue is IEnumerable<double> dEnum) return FormatSeries(dEnum.Select(d => (float)d));
            if (rawValue is string s) return s;
            return rawValue.ToString() ?? string.Empty;
        }

        public bool ParseEditValue(ReadOnlySpan<char> text, out object? parsedValue)
        {
            string s = text.ToString();
            if (string.IsNullOrWhiteSpace(s))
            {
                parsedValue = Array.Empty<float>();
                return true;
            }

            char sep = string.IsNullOrEmpty(SeriesSeparator) ? ',' : SeriesSeparator[0];
            string[] parts = s.Split(new[] { sep, ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var values = new List<float>(parts.Length);
            for (int i = 0; i < parts.Length; i++)
            {
                if (float.TryParse(parts[i], NumberStyles.Any, CultureInfo.InvariantCulture, out float v) ||
                    float.TryParse(parts[i], NumberStyles.Any, CultureInfo.CurrentCulture, out v))
                {
                    values.Add(v);
                }
            }
            parsedValue = values.ToArray();
            return true;
        }

        private string FormatSeries(IEnumerable<float> values)
        {
            var list = values as IList<float> ?? values.ToList();
            if (list.Count == 0) return string.Empty;
            float last = list[list.Count - 1];
            return list.Count.ToString(CultureInfo.InvariantCulture) + " pts · " +
                   last.ToString("0.##", CultureInfo.CurrentCulture);
        }
    }

    /// <summary>
    /// In-place hyperlink / URL repository item.
    /// </summary>
    public class RepositoryItemHyperLinkEdit : IRepositoryItemWinForms
    {
        public string EditorTypeName => "HyperLinkEdit";
        public string? NullText { get; set; }
        public bool IsEditable { get; set; } = true;

        public Control CreateInPlaceEditor()
        {
            return new ZHyperlinkEdit
            {
                IsEditable = IsEditable
            };
        }

        public string FormatValue(object? rawValue)
        {
            if (rawValue == null) return NullText ?? string.Empty;
            return rawValue.ToString() ?? string.Empty;
        }

        public bool ParseEditValue(ReadOnlySpan<char> text, out object? parsedValue)
        {
            parsedValue = text.ToString();
            return true;
        }
    }

    /// <summary>
    /// In-place multi-token / tag repository item.
    /// </summary>
    public class RepositoryItemTokenEdit : IRepositoryItemWinForms
    {
        public string EditorTypeName => "TokenEdit";
        public string? NullText { get; set; }
        public string Placeholder { get; set; } = "Add tag...";
        public string TokenSeparator { get; set; } = ",";
        public int MaxTokens { get; set; }

        public Control CreateInPlaceEditor()
        {
            return new ZTokenEdit
            {
                Placeholder = Placeholder,
                MaxTokens = MaxTokens
            };
        }

        public string FormatValue(object? rawValue)
        {
            if (rawValue == null) return NullText ?? string.Empty;
            if (rawValue is IEnumerable<string> tokens && !(rawValue is string))
                return string.Join(TokenSeparator + " ", tokens);
            return rawValue.ToString() ?? string.Empty;
        }

        public bool ParseEditValue(ReadOnlySpan<char> text, out object? parsedValue)
        {
            string s = text.ToString();
            if (string.IsNullOrWhiteSpace(s))
            {
                parsedValue = Array.Empty<string>();
                return true;
            }

            char sep = string.IsNullOrEmpty(TokenSeparator) ? ',' : TokenSeparator[0];
            parsedValue = s.Split(new[] { sep }, StringSplitOptions.RemoveEmptyEntries)
                .Select(t => t.Trim())
                .Where(t => t.Length > 0)
                .ToArray();
            return true;
        }
    }

    /// <summary>
    /// In-place color picker repository item.
    /// </summary>
    public class RepositoryItemColorEdit : IRepositoryItemWinForms
    {
        public string EditorTypeName => "ColorEdit";
        public string? NullText { get; set; }

        public Control CreateInPlaceEditor()
        {
            return new ZColorPicker();
        }

        public string FormatValue(object? rawValue)
        {
            if (rawValue == null) return NullText ?? string.Empty;
            if (rawValue is Color c)
            {
                if (c.IsEmpty) return NullText ?? string.Empty;
                return ColorTranslator.ToHtml(c);
            }
            if (rawValue is int argb)
                return ColorTranslator.ToHtml(Color.FromArgb(argb));
            return rawValue.ToString() ?? string.Empty;
        }

        public bool ParseEditValue(ReadOnlySpan<char> text, out object? parsedValue)
        {
            string s = text.Trim().ToString();
            if (string.IsNullOrEmpty(s))
            {
                parsedValue = Color.Empty;
                return true;
            }

            try
            {
                parsedValue = ColorTranslator.FromHtml(s);
                return true;
            }
            catch
            {
                if (int.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int argb))
                {
                    parsedValue = Color.FromArgb(argb);
                    return true;
                }
                parsedValue = null;
                return false;
            }
        }
    }
}
