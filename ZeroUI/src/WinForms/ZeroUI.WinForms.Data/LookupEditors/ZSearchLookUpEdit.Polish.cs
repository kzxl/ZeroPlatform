using System;
using System.Threading;
using System.Threading.Tasks;

namespace ZeroUI.WinForms.Editors
{
    public partial class ZSearchLookUpEdit
    {
        private CancellationTokenSource? _suggestCts;
        private int _suggestDebounceMs = 200;

        /// <summary>
        /// Debounce interval for async suggestion queries.
        /// </summary>
        public int SuggestDebounceMilliseconds
        {
            get => _suggestDebounceMs;
            set => _suggestDebounceMs = Math.Max(0, value);
        }

        /// <summary>
        /// Runs <paramref name="queryAsync"/> after debounce; cancels any in-flight request.
        /// </summary>
        protected async Task RunDebouncedSuggestAsync(Func<CancellationToken, Task> queryAsync)
        {
            _suggestCts?.Cancel();
            _suggestCts?.Dispose();
            _suggestCts = new CancellationTokenSource();
            var token = _suggestCts.Token;

            try
            {
                if (_suggestDebounceMs > 0)
                    await Task.Delay(_suggestDebounceMs, token).ConfigureAwait(true);
                if (token.IsCancellationRequested) return;
                await queryAsync(token).ConfigureAwait(true);
            }
            catch (OperationCanceledException)
            {
                // expected on rapid typing
            }
        }
    }
}
