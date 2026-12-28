using System;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ZeroAgent.Core.Embedding;
using ZeroAgent.Core.Engine;
using ZeroAgent.Core.Tools;
using ZeroUI.Core.AiMl;

namespace ZeroAgent.ZeroUI
{
    /// <summary>
    /// Configuration options for <see cref="ZeroAgentAiClientAdapter"/>.
    /// </summary>
    public sealed class ZeroAgentAiClientOptions
    {
        /// <summary>
        /// Model name reported on responses when the request does not specify <c>Model</c>.
        /// </summary>
        public string? DefaultModel { get; set; }

        /// <summary>
        /// Number of characters emitted per chunk when streaming is simulated from a buffered completion.
        /// Must be greater than zero.
        /// </summary>
        public int StreamChunkSize { get; set; } = 32;

        /// <summary>
        /// When <c>true</c>, malformed structured output is repaired with <see cref="JsonGrammarAutoHealer"/>.
        /// </summary>
        public bool HealStructuredJson { get; set; } = true;

        /// <summary>
        /// Maximum number of characters allowed in the assembled prompt. <c>0</c> means unlimited.
        /// </summary>
        public int MaxPromptChars { get; set; }

        /// <summary>
        /// Optional native token streamer. Receives the assembled prompt, a per-delta callback, and a cancellation token.
        /// When <c>null</c>, streaming is simulated by slicing a buffered completion.
        /// </summary>
        public Func<string, Action<string>, CancellationToken, Task>? NativeStreamer { get; set; }
    }

    /// <summary>
    /// Exposes a ZeroAgent <see cref="ILlmClient"/> (and optional <see cref="ITextEmbedder"/>)
    /// as a ZeroUI <see cref="IZeroAiClient"/>.
    /// </summary>
    public sealed class ZeroAgentAiClientAdapter : IZeroAiClient
    {
        private readonly ILlmClient _llmClient;
        private readonly ITextEmbedder? _embedder;
        private readonly ZeroAgentAiClientOptions _options;

        /// <summary>
        /// Initializes a new instance of the <see cref="ZeroAgentAiClientAdapter"/> class.
        /// </summary>
        /// <param name="llmClient">The underlying ZeroAgent completion client.</param>
        /// <param name="embedder">Optional text embedder used by <see cref="GenerateEmbeddingAsync"/>.</param>
        /// <param name="options">Optional adapter options.</param>
        public ZeroAgentAiClientAdapter(ILlmClient llmClient, ITextEmbedder? embedder = null, ZeroAgentAiClientOptions? options = null)
        {
            _llmClient = llmClient ?? throw new ArgumentNullException(nameof(llmClient));
            _embedder = embedder;
            _options = options ?? new ZeroAgentAiClientOptions();

            if (_options.StreamChunkSize <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(options), _options.StreamChunkSize, "StreamChunkSize must be greater than zero.");
            }
        }

        /// <inheritdoc />
        public async Task<ZeroAiResponse> CompleteAsync(ZeroAiRequest request, CancellationToken cancellationToken = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            cancellationToken.ThrowIfCancellationRequested();

            string assembled = AssemblePrompt(request);
            EnforcePromptLimit(assembled);

            var stopwatch = Stopwatch.StartNew();
            string raw = await _llmClient.CompleteAsync(assembled, cancellationToken).ConfigureAwait(false) ?? string.Empty;
            stopwatch.Stop();

            return BuildResponse(request, assembled, raw, stopwatch.Elapsed.TotalMilliseconds);
        }

        /// <inheritdoc />
        public async Task<ZeroAiStructuredResponse> CompleteStructuredAsync(ZeroAiStructuredRequest request, CancellationToken cancellationToken = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            cancellationToken.ThrowIfCancellationRequested();

            string assembled = AssembleStructuredPrompt(request);
            EnforcePromptLimit(assembled);

            var stopwatch = Stopwatch.StartNew();
            string raw = await _llmClient.CompleteAsync(assembled, cancellationToken).ConfigureAwait(false) ?? string.Empty;
            stopwatch.Stop();

            string payload = raw.Trim();
            bool isValid = IsValidJson(payload);

            if (!isValid && _options.HealStructuredJson)
            {
                string healed = JsonGrammarAutoHealer.Heal(raw);
                if (IsValidJson(healed))
                {
                    payload = healed;
                    isValid = true;
                }
            }

            return new ZeroAiStructuredResponse
            {
                JsonPayload = payload,
                Model = request.Model ?? _options.DefaultModel,
                InputTokens = EstimateTokens(assembled),
                OutputTokens = EstimateTokens(raw),
                LatencyMs = stopwatch.Elapsed.TotalMilliseconds,
                IsValidJson = isValid
            };
        }

        /// <inheritdoc />
        public async Task<ZeroAiResponse> StreamAsync(ZeroAiRequest request, Action<ZeroAiStreamChunk> onChunk, CancellationToken cancellationToken = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (onChunk == null) throw new ArgumentNullException(nameof(onChunk));
            cancellationToken.ThrowIfCancellationRequested();

            ZeroAiResponse response;
            var nativeStreamer = _options.NativeStreamer;

            if (nativeStreamer != null)
            {
                string assembled = AssemblePrompt(request);
                EnforcePromptLimit(assembled);

                var buffer = new StringBuilder();
                var stopwatch = Stopwatch.StartNew();
                await nativeStreamer(
                    assembled,
                    delta =>
                    {
                        if (string.IsNullOrEmpty(delta)) return;
                        buffer.Append(delta);
                        onChunk(new ZeroAiStreamChunk { DeltaText = delta, IsFinal = false });
                    },
                    cancellationToken).ConfigureAwait(false);
                stopwatch.Stop();

                response = BuildResponse(request, assembled, buffer.ToString(), stopwatch.Elapsed.TotalMilliseconds);
            }
            else
            {
                response = await CompleteAsync(request, cancellationToken).ConfigureAwait(false);

                string content = response.Content ?? string.Empty;
                int chunkSize = _options.StreamChunkSize;
                for (int offset = 0; offset < content.Length; offset += chunkSize)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    int length = Math.Min(chunkSize, content.Length - offset);
                    onChunk(new ZeroAiStreamChunk { DeltaText = content.Substring(offset, length), IsFinal = false });
                }
            }

            cancellationToken.ThrowIfCancellationRequested();
            onChunk(new ZeroAiStreamChunk { DeltaText = string.Empty, IsFinal = true });
            return response;
        }

        /// <inheritdoc />
        public Task<float[]> GenerateEmbeddingAsync(string text, string? model = null, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (_embedder == null)
            {
                throw new InvalidOperationException("No ITextEmbedder was configured for this ZeroAgentAiClientAdapter.");
            }

            return Task.FromResult(_embedder.Embed(text ?? string.Empty));
        }

        private ZeroAiResponse BuildResponse(ZeroAiRequest request, string assembled, string raw, double latencyMs)
        {
            var response = new ZeroAiResponse
            {
                Content = raw,
                Model = request.Model ?? _options.DefaultModel,
                InputTokens = EstimateTokens(assembled),
                OutputTokens = EstimateTokens(raw),
                LatencyMs = latencyMs
            };

            if (ToolCallParser.TryParseToolCall(raw, out var parsed) && parsed != null)
            {
                response.ToolCalls.Add(new ZeroAiToolCall
                {
                    CallId = parsed.CallId,
                    ToolName = parsed.ToolName,
                    ArgumentsJson = parsed.ArgumentsJson
                });
            }

            return response;
        }

        private static string AssemblePrompt(ZeroAiRequest request)
        {
            var builder = new StringBuilder();

            if (!string.IsNullOrWhiteSpace(request.SystemPrompt))
            {
                builder.Append(request.SystemPrompt!.Trim()).Append("\n\n");
            }

            var tools = request.Tools;
            if (tools != null && tools.Count > 0)
            {
                builder.Append("Available tools:\n");
                foreach (var tool in tools)
                {
                    if (tool == null) continue;
                    builder.Append("- ").Append(tool.Name).Append(": ").Append(tool.Description).Append('\n');
                    if (!string.IsNullOrWhiteSpace(tool.JsonSchema))
                    {
                        builder.Append("  Parameters (JSON Schema): ").Append(tool.JsonSchema).Append('\n');
                    }
                    if (tool.RequiresHumanApproval)
                    {
                        builder.Append("  Requires human approval: true\n");
                    }
                }
                builder.Append("To invoke a tool, respond with <tool_call>{\"name\": \"<tool>\", \"arguments\": { ... }}</tool_call>.\n\n");
            }

            builder.Append(request.Prompt ?? string.Empty);
            return builder.ToString();
        }

        private static string AssembleStructuredPrompt(ZeroAiStructuredRequest request)
        {
            var builder = new StringBuilder();

            if (!string.IsNullOrWhiteSpace(request.SystemPrompt))
            {
                builder.Append(request.SystemPrompt!.Trim()).Append("\n\n");
            }

            builder.Append("Respond ONLY with a single JSON value that conforms to the following JSON Schema. ")
                   .Append("Do not include explanations or Markdown code fences.\n")
                   .Append("JSON Schema:\n")
                   .Append(request.OutputJsonSchema ?? string.Empty)
                   .Append("\n\n")
                   .Append(request.Prompt ?? string.Empty);

            return builder.ToString();
        }

        private void EnforcePromptLimit(string assembled)
        {
            int max = _options.MaxPromptChars;
            if (max > 0 && assembled.Length > max)
            {
                throw new ArgumentException(
                    $"Assembled prompt length ({assembled.Length}) exceeds MaxPromptChars ({max}).",
                    "request");
            }
        }

        private static bool IsValidJson(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;

            try
            {
                using (JsonDocument.Parse(text))
                {
                    return true;
                }
            }
            catch (JsonException)
            {
                return false;
            }
        }

        private static int EstimateTokens(string? text) => ((text?.Length ?? 0) + 3) / 4;
    }
}
