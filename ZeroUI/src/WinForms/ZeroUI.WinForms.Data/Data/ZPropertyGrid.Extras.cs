using System.ComponentModel;
using System.Windows.Forms;
using ZeroUI.Core.Data;

namespace ZeroUI.WinForms.Data
{
    public partial class ZPropertyGrid
    {
        /// <summary>
        /// Resets the currently selected property to its annotated default value when available.
        /// </summary>
        public bool ResetSelectedProperty()
        {
            if (_selectedItem == null || _selectedItem.IsReadOnly)
                return false;

            if (_selectedItem.DefaultValue == null)
                return false;

            _selectedItem.Value = _selectedItem.DefaultValue;
            RebuildPropertyTree();
            return true;
        }

        /// <summary>
        /// Expands every category in the inspector.
        /// </summary>
        public void ExpandAllCategories()
        {
            foreach (var cat in _model.Categories)
                cat.IsExpanded = true;
            RebuildPropertyTree();
        }

        /// <summary>
        /// Collapses every category in the inspector.
        /// </summary>
        public void CollapseAllCategories()
        {
            foreach (var cat in _model.Categories)
                cat.IsExpanded = false;
            RebuildPropertyTree();
        }

        /// <summary>
        /// Applies a search filter string (same as typing in the search box).
        /// </summary>
        public void SetSearchFilter(string? filter)
        {
            string text = filter?.Trim() ?? string.Empty;
            if (_searchBox.Text != text)
                _searchBox.Text = text;
            else
            {
                _model.SearchFilter = text;
                RebuildPropertyTree();
            }
        }
    }
}
