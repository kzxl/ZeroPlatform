using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using ZeroUI.WinForms.Commands;
using ZeroUI.WinForms.Icons;

namespace ZeroUI.WinForms.Navigation
{
    /// <summary>
    /// Lightweight command router for menus/toolbars/ribbon shortcut binding.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Navigation")]
    [Description("Command manager for shared UI commands and keyboard shortcuts")]
    [ToolboxBitmap(typeof(ZeroIcons), "ZeroToolBar.bmp")]
    public class ZBarManager : Component, IMessageFilter
    {
        private readonly Dictionary<string, IUICommand> _commands = new Dictionary<string, IUICommand>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<Keys, IUICommand> _shortcuts = new Dictionary<Keys, IUICommand>();
        private bool _filterInstalled;

        [Browsable(false)]
        public IReadOnlyDictionary<string, IUICommand> Commands => _commands;

        public void Register(IUICommand command)
        {
            if (command == null) throw new ArgumentNullException(nameof(command));
            _commands[command.Id] = command;
            if (command.Shortcut != Keys.None)
                _shortcuts[command.Shortcut] = command;
            EnsureFilter();
        }

        public bool TryExecute(string commandId)
        {
            if (!_commands.TryGetValue(commandId, out var cmd)) return false;
            if (!cmd.CanExecute) return false;
            cmd.Execute();
            return true;
        }

        public bool PreFilterMessage(ref Message m)
        {
            const int WM_KEYDOWN = 0x100;
            if (m.Msg != WM_KEYDOWN) return false;

            Keys key = (Keys)(int)m.WParam | Control.ModifierKeys;
            if (_shortcuts.TryGetValue(key, out var cmd) && cmd.CanExecute)
            {
                cmd.Execute();
                return true;
            }
            return false;
        }

        private void EnsureFilter()
        {
            if (_filterInstalled) return;
            Application.AddMessageFilter(this);
            _filterInstalled = true;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _filterInstalled)
            {
                Application.RemoveMessageFilter(this);
                _filterInstalled = false;
            }
            base.Dispose(disposing);
        }
    }
}
