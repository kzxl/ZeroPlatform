using System;
using System.Windows.Forms;
using ZeroUI.WinForms.DataGrid.Repositories;
using Xunit;

namespace ZeroUI.Desktop.Tests
{
    public class WinFormsRepositoryItemMatrixTests
    {
        [Fact]
        public void ExtendedRepositoryItems_CreateEditorsWithoutThrowing()
        {
            StaTestRunner.Run(() =>
            {
                IRepositoryItemWinForms[] items =
                {
                    new RepositoryItemProgressBar(),
                    new RepositoryItemButtonEdit(),
                    new RepositoryItemMemoEdit(),
                    new RepositoryItemImageComboBox(),
                    new RepositoryItemSparkline(),
                    new RepositoryItemHyperLinkEdit(),
                    new RepositoryItemTokenEdit(),
                    new RepositoryItemColorEdit()
                };

                foreach (IRepositoryItemWinForms item in items)
                {
                    using Control editor = item.CreateInPlaceEditor();
                    Assert.NotNull(editor);
                    _ = item.FormatValue(null);
                    item.ParseEditValue(ReadOnlySpan<char>.Empty, out _);
                }
            });
        }
    }
}
