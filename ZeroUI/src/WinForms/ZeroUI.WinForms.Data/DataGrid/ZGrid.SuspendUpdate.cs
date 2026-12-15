using System;
using System.Drawing;

namespace ZeroUI.WinForms.DataGrid
{
    public partial class ZGrid
    {
        private int _updateSuspendCount;
        private bool _pendingStructureRefresh;
        private bool _pendingScrollBarUpdate;
        private bool _pendingDetailLayout;
        private bool _pendingFullRepaint;
        private Rectangle _pendingRepaintRect = Rectangle.Empty;
        private int _pendingRepaintScrollX;
        private int _pendingRepaintScrollY;
        private bool _pendingRepaintScrollCaptured;

        /// <summary>
        /// Gets a value indicating whether the grid is inside a <see cref="BeginUpdate"/>/<see cref="EndUpdate"/> block.
        /// </summary>
        public bool IsUpdating => _updateSuspendCount > 0;

        /// <summary>
        /// Suppresses the repaint, scrollbar and structure-refresh work triggered by data mutations until the
        /// matching <see cref="EndUpdate"/>. Nestable. Geometry reported by the grid stays at its pre-batch state
        /// while suspended; call <see cref="RefreshData"/> after <see cref="EndUpdate"/> only if you also need
        /// <see cref="VisualRowCount"/> to be current inside the block.
        /// </summary>
        public void BeginUpdate()
        {
            _updateSuspendCount++;
        }

        /// <summary>
        /// Releases one <see cref="BeginUpdate"/> level and applies the coalesced work when the last level exits.
        /// Unbalanced calls are clamped to zero.
        /// </summary>
        public void EndUpdate()
        {
            if (_updateSuspendCount > 0) _updateSuspendCount--;
            if (_updateSuspendCount == 0) FlushDeferredUpdates();
        }

        private void FlushDeferredUpdates()
        {
            bool structure = _pendingStructureRefresh;
            bool scrollBars = _pendingScrollBarUpdate;
            bool detailLayout = _pendingDetailLayout;
            bool fullRepaint = _pendingFullRepaint;
            Rectangle rect = _pendingRepaintRect;
            bool rectValid = _pendingRepaintScrollCaptured;
            int rectScrollX = _pendingRepaintScrollX;
            int rectScrollY = _pendingRepaintScrollY;

            _pendingStructureRefresh = false;
            _pendingScrollBarUpdate = false;
            _pendingDetailLayout = false;
            _pendingFullRepaint = false;
            _pendingRepaintRect = Rectangle.Empty;
            _pendingRepaintScrollCaptured = false;

            if (structure)
            {
                // RefreshData re-applies grouping, scrollbars, detail layout and repaints on its own.
                RefreshData();
                return;
            }

            if (scrollBars) UpdateScrollBars();
            if (detailLayout) UpdateDetailControlsLayout();

            // Deferred rectangles are client coordinates, so they are only reusable when the viewport has not moved.
            if (fullRepaint || (rectValid && (rectScrollX != _scrollX || rectScrollY != _scrollY)))
            {
                Invalidate();
            }
            else if (!rect.IsEmpty)
            {
                Invalidate(rect);
            }
        }

        private bool ShouldDeferStructureRefresh()
        {
            if (!IsUpdating) return false;
            _pendingStructureRefresh = true;
            return true;
        }

        private void DeferOrInvalidate(Rectangle bounds)
        {
            if (!IsUpdating)
            {
                Invalidate(bounds);
                return;
            }

            if (!_pendingRepaintScrollCaptured)
            {
                _pendingRepaintScrollX = _scrollX;
                _pendingRepaintScrollY = _scrollY;
                _pendingRepaintScrollCaptured = true;
                _pendingRepaintRect = bounds;
            }
            else
            {
                _pendingRepaintRect = _pendingRepaintRect.IsEmpty ? bounds : Rectangle.Union(_pendingRepaintRect, bounds);
            }
        }

        private void DeferOrInvalidateAll()
        {
            if (!IsUpdating)
            {
                Invalidate();
                return;
            }

            _pendingFullRepaint = true;
        }
    }
}
