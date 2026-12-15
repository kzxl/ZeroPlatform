using System;
using System.Collections.Generic;
using ZeroUI.Core.Data;
using ZeroUI.Core.FormatRules;
using Xunit;

namespace ZeroUI.Core.Tests
{
    public class FormatRuleEngineTests
    {
        [Fact]
        public void TryApply_HighlightGreaterThan_ProducesBgrToken()
        {
            var rules = new List<ConditionalFormattingRule>
            {
                new ConditionalFormattingRule(0, ConditionOperator.GreaterThan, 100.0, 0xFFFF0000, 0xFFFFFFFF)
            };

            Assert.True(FormatRuleEngine.TryApply(rules, 0, "150".AsSpan(), out CellStyleToken token));
            Assert.True(token.HasBackground);
            Assert.True(token.HasTextColor);
            Assert.Equal(FormatRuleEngine.ArgbToBgr(0xFFFF0000), token.BackColorBgr);
            Assert.Equal(FormatRuleEngine.ArgbToBgr(0xFFFFFFFF), token.TextColorBgr);
        }

        [Fact]
        public void TryApply_SkipsOtherColumns()
        {
            var rules = new List<ConditionalFormattingRule>
            {
                new ConditionalFormattingRule(2, ConditionOperator.GreaterThan, 10.0, 0xFF00FF00, 0)
            };

            Assert.False(FormatRuleEngine.TryApply(rules, 0, "50".AsSpan(), out _));
        }

        [Fact]
        public void TryApply_ContainsText_MatchesCaseInsensitive()
        {
            var rules = new List<ConditionalFormattingRule>
            {
                new ConditionalFormattingRule
                {
                    ColumnIndex = 1,
                    RuleType = ConditionalRuleType.Highlight,
                    Operator = ConditionOperator.Contains,
                    TextPattern = "err",
                    BackColor = 0xFFFFFF00,
                    TextColor = 0xFF000000
                }
            };

            Assert.True(FormatRuleEngine.TryApply(rules, 1, "Critical ERROR".AsSpan(), out CellStyleToken token));
            Assert.True(token.HasBackground);
        }

        [Fact]
        public void ArgbToBgr_SwapsChannels()
        {
            // ARGB red 0xFFFF0000 -> BGR 0x000000FF
            Assert.Equal(0x000000FFu, FormatRuleEngine.ArgbToBgr(0xFFFF0000));
        }
    }
}
