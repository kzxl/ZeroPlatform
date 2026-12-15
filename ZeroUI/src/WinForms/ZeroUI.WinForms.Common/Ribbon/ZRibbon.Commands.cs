using System;
using ZeroUI.WinForms.Commands;

namespace ZeroUI.WinForms.Ribbon
{
    public partial class ZRibbon
    {
        /// <summary>
        /// Adds a large ribbon button bound to an <see cref="IUICommand"/>.
        /// </summary>
        public RibbonItem AddCommand(RibbonGroup group, IUICommand command, bool large = true)
        {
            if (group == null) throw new ArgumentNullException(nameof(group));
            if (command == null) throw new ArgumentNullException(nameof(command));

            EventHandler handler = (s, e) => command.Execute();
            var item = large
                ? group.AddLargeButton(command.Text, null, handler)
                : group.AddSmallButton(command.Text, null, handler);
            item.Id = command.Id;
            item.Enabled = command.CanExecute;
            command.CanExecuteChanged += (s, e) =>
            {
                item.Enabled = command.CanExecute;
                Invalidate();
            };
            return item;
        }
    }
}
