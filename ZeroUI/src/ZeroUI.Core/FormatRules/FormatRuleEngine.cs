using System;
using System.Collections.Generic;
using System.Globalization;
using ZeroUI.Core.Data;

namespace ZeroUI.Core.FormatRules
{
    /// <summary>
    /// Evaluates <see cref="ConditionalFormattingRule"/> items into a <see cref="CellStyleToken"/>
    /// for visible cells only. First matching highlight wins; color-scale / data-bar may still apply.
    /// </summary>
    public static class FormatRuleEngine
    {
        public static bool TryApply(
            IReadOnlyList<ConditionalFormattingRule> rules,
            int columnIndex,
            ReadOnlySpan<char> cellText,
            out CellStyleToken token)
        {
            token = CellStyleToken.Empty;
            if (rules == null || rules.Count == 0)
                return false;

            bool matched = false;
            double? numeric = null;

            for (int i = 0; i < rules.Count; i++)
            {
                ConditionalFormattingRule rule = rules[i];
                if (rule == null)
                    continue;
                if (rule.ColumnIndex >= 0 && rule.ColumnIndex != columnIndex)
                    continue;

                if (rule.RuleType == ConditionalRuleType.Highlight)
                {
                    if (rule.Operator == ConditionOperator.Contains)
                    {
                        if (rule.EvaluateText(cellText, out uint back, out uint text))
                        {
                            ApplyArgb(ref token, back, text);
                            matched = true;
                            break;
                        }
                    }
                    else
                    {
                        if (!numeric.HasValue)
                            numeric = TryParseDouble(cellText);
                        if (numeric.HasValue && rule.EvaluateNumeric(numeric.Value, out uint back, out uint text))
                        {
                            ApplyArgb(ref token, back, text);
                            matched = true;
                            break;
                        }
                    }
                }
                else if (rule.RuleType == ConditionalRuleType.ColorScale)
                {
                    if (!numeric.HasValue)
                        numeric = TryParseDouble(cellText);
                    if (numeric.HasValue && rule.EvaluateNumeric(numeric.Value, out uint back, out uint text))
                    {
                        ApplyArgb(ref token, back, text);
                        matched = true;
                    }
                }
                else if (rule.RuleType == ConditionalRuleType.DataBar)
                {
                    if (!numeric.HasValue)
                        numeric = TryParseDouble(cellText);
                    if (numeric.HasValue && rule.MaxScaleValue > rule.MinScaleValue)
                    {
                        double ratio = (numeric.Value - rule.MinScaleValue) / (rule.MaxScaleValue - rule.MinScaleValue);
                        if (ratio < 0.0) ratio = 0.0;
                        if (ratio > 1.0) ratio = 1.0;
                        token.DataBarPercent = (float)ratio;
                        matched = true;
                    }
                }
            }

            return matched;
        }

        /// <summary>Converts 0xAARRGGBB rule colors into Win32 BGR used by <see cref="CellValueBuffer"/>.</summary>
        public static uint ArgbToBgr(uint argb)
        {
            byte r = (byte)((argb >> 16) & 0xFF);
            byte g = (byte)((argb >> 8) & 0xFF);
            byte b = (byte)(argb & 0xFF);
            return (uint)(r | (g << 8) | (b << 16));
        }

        private static void ApplyArgb(ref CellStyleToken token, uint backArgb, uint textArgb)
        {
            if (backArgb != 0)
            {
                token.BackColorBgr = ArgbToBgr(backArgb);
                token.HasBackground = true;
            }
            if (textArgb != 0)
            {
                token.TextColorBgr = ArgbToBgr(textArgb);
                token.HasTextColor = true;
            }
        }

        private static double? TryParseDouble(ReadOnlySpan<char> text)
        {
            if (text.IsEmpty)
                return null;
#if NET8_0_OR_GREATER
            if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
                return value;
#else
            if (double.TryParse(text.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
                return value;
#endif
            return null;
        }
    }
}
