using System;
using System.Drawing;

namespace ZeroUI.WinForms.Data
{
    public partial class ZTreeList
    {
        private int _updateSuspendCount;
        private bool _pendingRebuildVisible;
        private bool _pendingScrollBars;
        private bool _pendingFullRepaint;

        /// <summary>
        /// Gets whether the control is inside a <see cref="BeginUpdate"/>/<see cref="EndUpdate"/> block.
        /// </summary>
        public bool IsUpdating => _updateSuspendCount > 0;

        /// <summary>
        /// Suppresses rebuild/repaint work until the matching <see cref="EndUpdate"/>. Nestable.
        /// </summary>
        public void BeginUpdate()
        {
            _updateSuspendCount++;
        }

        /// <summary>
        /// Releases one <see cref="BeginUpdate"/> level and flushes coalesced work at the last level.
        /// </summary>
        public void EndUpdate()
        {
            if (_updateSuspendCount > 0)
                _updateSuspendCount--;

            if (_updateSuspendCount == 0)
                FlushDeferredUpdates();
        }

        private void RequestRebuildVisible()
        {
            if (_updateSuspendCount > 0)
            {
                _pendingRebuildVisible = true;
                return;
            }

            UpdateVisibleNodes();
        }

        private void RequestScrollBarUpdate()
        {
            if (_updateSuspendCount > 0)
            {
                _pendingScrollBars = true;
                return;
            }

            UpdateScrollBar();
        }

        private void RequestRepaint()
        {
            if (_updateSuspendCount > 0)
            {
                _pendingFullRepaint = true;
                return;
            }

            Invalidate();
        }

        private void FlushDeferredUpdates()
        {
            bool rebuild = _pendingRebuildVisible;
            bool scroll = _pendingScrollBars;
            bool repaint = _pendingFullRepaint;

            _pendingRebuildVisible = false;
            _pendingScrollBars = false;
            _pendingFullRepaint = false;

            if (rebuild)
            {
                UpdateVisibleNodes();
                Invalidate();
                return;
            }

            if (scroll)
                UpdateScrollBar();

            if (repaint)
                Invalidate();
        }
    }
}
