using System;
using System.Threading;
using System.Threading.Tasks;
using ZeroAgent.Core.Engine;
using ZeroUI.Core.AiMl;

namespace ZeroAgent.ZeroUI
{
    /// <summary>
    /// Exposes a ZeroUI <see cref="IZeroAiClient"/> as a ZeroAgent <see cref="ILlmClient"/>,
    /// allowing ReAct agents and swarms to run on any ZeroUI AI backend.
    /// </summary>
    public sealed class ZeroAiClientLlmAdapter : ILlmClient
    {
        private readonly IZeroAiClient _aiClient;
        private readonly string? _defaultModel;
        private readonly string? _systemPrompt;

        /// <summary>
        /// Initializes a new instance of the <see cref="ZeroAiClientLlmAdapter"/> class.
        /// </summary>
        /// <param name="aiClient">The ZeroUI AI client to forward completions to.</param>
        /// <param name="defaultModel">Optional model name set on every forwarded request.</param>
        /// <param name="systemPrompt">Optional system prompt set on every forwarded request.</param>
        public ZeroAiClientLlmAdapter(IZeroAiClient aiClient, string? defaultModel = null, string? systemPrompt = null)
        {
            _aiClient = aiClient ?? throw new ArgumentNullException(nameof(aiClient));
            _defaultModel = defaultModel;
            _systemPrompt = systemPrompt;
        }

        /// <inheritdoc />
        public async Task<string> CompleteAsync(string prompt, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var request = new ZeroAiRequest
            {
                Prompt = prompt ?? string.Empty,
                SystemPrompt = _systemPrompt,
                Model = _defaultModel
            };

            var response = await _aiClient.CompleteAsync(request, cancellationToken).ConfigureAwait(false);
            return response?.Content ?? string.Empty;
        }
    }
}
