using System;
using ZeroUI.Core.Data;
using ZeroUI.Core.FormatRules;

namespace ZeroUI.WinForms.DataGrid
{
    public partial class ZGrid
    {
        /// <summary>
        /// Alias for <see cref="ConditionalRules"/> — conditional format rules evaluated for visible cells.
        /// </summary>
        public System.Collections.Generic.List<ConditionalFormattingRule> FormatRules => ConditionalRules;

        private void ApplyFormatRulesToBuffer(int columnIndex, ref CellValueBuffer buffer)
        {
            if (_conditionalRules.Count == 0)
                return;

            if (!FormatRuleEngine.TryApply(_conditionalRules, columnIndex, buffer.Text, out CellStyleToken token))
                return;

            if (token.HasBackground)
            {
                buffer.BackColor = token.BackColorBgr;
                buffer.HasCustomBackground = true;
            }
            if (token.HasTextColor)
                buffer.TextColor = token.TextColorBgr;
            if (token.IsBold)
                buffer.IsBold = true;
            if (token.DataBarPercent >= 0f)
                buffer.DataBarPercent = token.DataBarPercent;
        }
    }
}
