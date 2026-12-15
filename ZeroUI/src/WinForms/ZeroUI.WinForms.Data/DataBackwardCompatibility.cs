using System;
using System.ComponentModel;

namespace ZeroUI.WinForms.Data
{
    [Obsolete("Please migrate to ZTreeList instead.")]
    public class TreeListLegacy : ZeroUI.WinForms.Data.ZTreeList { }

    [Obsolete("Please migrate to ZTreeNode instead.")]
    public class ZeroTreeNodeLegacy : ZeroUI.WinForms.Data.ZTreeNode
    {
        public ZeroTreeNodeLegacy() { }
        public ZeroTreeNodeLegacy(string text, string icon = "", string subText = "") : base(text, icon, subText) { }
    }

    [Obsolete("Please migrate to ZPropertyGrid instead.")]
    public class PropertyGridControlLegacy : ZeroUI.WinForms.Data.ZPropertyGrid { }

    [Obsolete("Please migrate to ZListView instead.")]
    public class ListViewControlLegacy : ZeroUI.WinForms.Data.ZListView { }

    [Obsolete("Please migrate to ZListView instead.")]
    [ToolboxItem(false)]
    public class ZeroListViewLegacy : ZeroUI.WinForms.Data.ZListView { }
}
