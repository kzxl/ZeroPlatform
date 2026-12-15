using System;
using System.Windows.Forms;

namespace ZeroUI.WinForms.Commands
{
    /// <summary>
    /// Framework-neutral UI command contract shared by Ribbon, ToolBar, and menus.
    /// </summary>
    public interface IUICommand
    {
        string Id { get; }
        string Text { get; }
        string? Glyph { get; }
        Keys Shortcut { get; }
        bool CanExecute { get; }
        void Execute();
        event EventHandler? CanExecuteChanged;
    }

    /// <summary>
    /// Lightweight <see cref="IUICommand"/> implementation.
    /// </summary>
    public sealed class UICommand : IUICommand
    {
        private readonly Action _execute;
        private readonly Func<bool>? _canExecute;

        public UICommand(string id, string text, Action execute, Func<bool>? canExecute = null, string? glyph = null, Keys shortcut = Keys.None)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Text = text ?? string.Empty;
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
            Glyph = glyph;
            Shortcut = shortcut;
        }

        public string Id { get; }
        public string Text { get; }
        public string? Glyph { get; }
        public Keys Shortcut { get; }
        public bool CanExecute => _canExecute?.Invoke() ?? true;

        public event EventHandler? CanExecuteChanged;

        public void Execute()
        {
            if (!CanExecute) return;
            _execute();
        }

        public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
