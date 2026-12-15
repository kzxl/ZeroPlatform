using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using ZeroUI.WinForms.Icons;
using ZeroUI.WinForms.Navigation;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Docking
{
    /// <summary>
    /// Tabbed document host for center MDI-style workspaces.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Layout")]
    [Description("Tabbed document host for multi-document workspaces")]
    [ToolboxBitmap(typeof(ZeroIcons), "ZeroTabControl.bmp")]
    public class ZDocumentHost : Control
    {
        private readonly ZTabControl _tabs = new ZTabControl
        {
            Dock = DockStyle.Fill,
            TabStyle = TabStyle.Card
        };

        public event EventHandler? ActiveDocumentChanged;

        public ZDocumentHost()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            Controls.Add(_tabs);
            _tabs.SelectedIndexChanged += (s, e) => ActiveDocumentChanged?.Invoke(this, EventArgs.Empty);
            ZeroTheme.ThemeChanged += (s, e) => Invalidate();
            BackColor = ZeroTheme.Colors.Background;
        }

        [Browsable(false)]
        public ZTabControl Tabs => _tabs;

        [Browsable(false)]
        public Control? ActiveDocument =>
            _tabs.SelectedIndex >= 0 && _tabs.SelectedIndex < _tabs.TabPages.Count
                ? _tabs.TabPages[_tabs.SelectedIndex]
                : null;

        public TabPageEx AddDocument(string title, Control content, bool select = true)
        {
            var page = _tabs.AddTab(title);
            content.Dock = DockStyle.Fill;
            page.Controls.Add(content);
            if (select)
                _tabs.SelectedIndex = _tabs.TabPages.Count - 1;
            return page;
        }

        public bool CloseDocument(TabPageEx page)
        {
            if (!_tabs.TabPages.Contains(page)) return false;
            _tabs.TabPages.Remove(page);
            page.Dispose();
            return true;
        }
    }
}
