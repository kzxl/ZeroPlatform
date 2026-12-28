using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using ZeroAgent.Core.Embedding;
using ZeroAgent.Core.Engine;
using ZeroAgent.ZeroUI;
using ZeroUI.Core.AiMl;

namespace ZeroAgent.Tests
{
    public class ZeroAgentAiClientAdapterTests
    {
        private sealed class FakeLlmClient : ILlmClient
        {
            private readonly Func<string, string> _responder;

            public FakeLlmClient(string response) : this(_ => response) { }

            public FakeLlmClient(Func<string, string> responder) => _responder = responder;

            public List<string> Prompts { get; } = new List<string>();

            public Task<string> CompleteAsync(string prompt, CancellationToken cancellationToken = default)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Prompts.Add(prompt);
                return Task.FromResult(_responder(prompt));
            }
        }

        private static ZeroAiRequest Request(string prompt) => new ZeroAiRequest { Prompt = prompt };

        // ---- CompleteAsync ----

        [Fact]
        public void Constructor_NullLlmClient_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new ZeroAgentAiClientAdapter(null!));
        }

        [Fact]
        public void Constructor_NonPositiveChunkSize_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new ZeroAgentAiClientAdapter(new FakeLlmClient("x"), null, new ZeroAgentAiClientOptions { StreamChunkSize = 0 }));
        }

        [Fact]
        public async Task CompleteAsync_AssemblesSystemPromptToolsAndPrompt()
        {
            var llm = new FakeLlmClient("Hello there.");
            var adapter = new ZeroAgentAiClientAdapter(llm, null, new ZeroAgentAiClientOptions { DefaultModel = "zero-local" });

            var request = new ZeroAiRequest
            {
                Prompt = "What is the stock of item A?",
                SystemPrompt = "You are an inventory assistant.",
                Tools = new List<ZeroAiToolDefinition>
                {
                    new ZeroAiToolDefinition
                    {
                        Name = "get_stock",
                        Description = "Returns the on-hand quantity.",
                        JsonSchema = "{\"type\":\"object\",\"properties\":{\"sku\":{\"type\":\"string\"}}}",
                        RequiresHumanApproval = true
                    }
                }
            };

            var response = await adapter.CompleteAsync(request);

            string prompt = Assert.Single(llm.Prompts);
            int systemIdx = prompt.IndexOf("You are an inventory assistant.", StringComparison.Ordinal);
            int toolIdx = prompt.IndexOf("get_stock", StringComparison.Ordinal);
            int userIdx = prompt.IndexOf("What is the stock of item A?", StringComparison.Ordinal);
            Assert.True(systemIdx >= 0 && toolIdx > systemIdx && userIdx > toolIdx);
            Assert.Contains("Returns the on-hand quantity.", prompt);
            Assert.Contains("\"sku\"", prompt);
            Assert.Contains("Requires human approval: true", prompt);

            Assert.Equal("Hello there.", response.Content);
            Assert.Equal("zero-local", response.Model);
            Assert.Equal((prompt.Length + 3) / 4, response.InputTokens);
            Assert.Equal(("Hello there.".Length + 3) / 4, response.OutputTokens);
            Assert.True(response.LatencyMs >= 0);
            Assert.Empty(response.ToolCalls);
        }

        [Fact]
        public async Task CompleteAsync_RequestModelOverridesDefaultModel()
        {
            var adapter = new ZeroAgentAiClientAdapter(new FakeLlmClient("ok"), null, new ZeroAgentAiClientOptions { DefaultModel = "default" });

            var response = await adapter.CompleteAsync(new ZeroAiRequest { Prompt = "hi", Model = "explicit" });

            Assert.Equal("explicit", response.Model);
        }

        [Fact]
        public async Task CompleteAsync_ExtractsToolCall()
        {
            var llm = new FakeLlmClient("<tool_call>{\"name\": \"get_stock\", \"arguments\": {\"sku\": \"A-1\"}, \"id\": \"call_42\"}</tool_call>");
            var adapter = new ZeroAgentAiClientAdapter(llm);

            var response = await adapter.CompleteAsync(Request("check stock"));

            var call = Assert.Single(response.ToolCalls);
            Assert.Equal("call_42", call.CallId);
            Assert.Equal("get_stock", call.ToolName);
            using var args = JsonDocument.Parse(call.ArgumentsJson);
            Assert.Equal("A-1", args.RootElement.GetProperty("sku").GetString());
        }

        [Fact]
        public async Task CompleteAsync_MaxPromptCharsExceeded_ThrowsArgumentException()
        {
            var llm = new FakeLlmClient("unused");
            var adapter = new ZeroAgentAiClientAdapter(llm, null, new ZeroAgentAiClientOptions { MaxPromptChars = 10 });

            await Assert.ThrowsAsync<ArgumentException>(() => adapter.CompleteAsync(Request(new string('x', 11))));
            Assert.Empty(llm.Prompts);
        }

        [Fact]
        public async Task CompleteAsync_NullRequest_Throws()
        {
            var adapter = new ZeroAgentAiClientAdapter(new FakeLlmClient("x"));
            await Assert.ThrowsAsync<ArgumentNullException>(() => adapter.CompleteAsync(null!));
        }

        // ---- CompleteStructuredAsync ----

        [Fact]
        public async Task CompleteStructuredAsync_ValidJson_ReturnsPayloadAndIncludesSchema()
        {
            const string schema = "{\"type\":\"object\",\"properties\":{\"total\":{\"type\":\"number\"}}}";
            var llm = new FakeLlmClient("{\"total\": 42, \"note\": \"a: b, c\"}");
            var adapter = new ZeroAgentAiClientAdapter(llm);

            var response = await adapter.CompleteStructuredAsync(new ZeroAiStructuredRequest
            {
                Prompt = "Sum the order lines.",
                SystemPrompt = "You are a calculator.",
                OutputJsonSchema = schema
            });

            string prompt = Assert.Single(llm.Prompts);
            Assert.Contains(schema, prompt);
            Assert.Contains("You are a calculator.", prompt);
            Assert.Contains("Sum the order lines.", prompt);

            Assert.True(response.IsValidJson);
            using var doc = JsonDocument.Parse(response.JsonPayload);
            Assert.Equal(42, doc.RootElement.GetProperty("total").GetInt32());
            Assert.Equal("a: b, c", doc.RootElement.GetProperty("note").GetString());
        }

        [Fact]
        public async Task CompleteStructuredAsync_MalformedJson_IsAutoHealed()
        {
            var llm = new FakeLlmClient("```json\n{ total: 42, status: 'ok', }\n```");
            var adapter = new ZeroAgentAiClientAdapter(llm);

            var response = await adapter.CompleteStructuredAsync(new ZeroAiStructuredRequest
            {
                Prompt = "Sum.",
                OutputJsonSchema = "{}"
            });

            Assert.True(response.IsValidJson);
            using var doc = JsonDocument.Parse(response.JsonPayload);
            Assert.Equal(42, doc.RootElement.GetProperty("total").GetInt32());
            Assert.Equal("ok", doc.RootElement.GetProperty("status").GetString());
        }

        [Fact]
        public async Task CompleteStructuredAsync_UnhealableJson_ReportsInvalid()
        {
            var adapter = new ZeroAgentAiClientAdapter(new FakeLlmClient("I cannot answer that"));

            var response = await adapter.CompleteStructuredAsync(new ZeroAiStructuredRequest
            {
                Prompt = "Sum.",
                OutputJsonSchema = "{}"
            });

            Assert.False(response.IsValidJson);
        }

        [Fact]
        public async Task CompleteStructuredAsync_HealingDisabled_ReportsInvalidForMalformedJson()
        {
            var adapter = new ZeroAgentAiClientAdapter(
                new FakeLlmClient("{ total: 42, }"),
                null,
                new ZeroAgentAiClientOptions { HealStructuredJson = false });

            var response = await adapter.CompleteStructuredAsync(new ZeroAiStructuredRequest { Prompt = "Sum.", OutputJsonSchema = "{}" });

            Assert.False(response.IsValidJson);
            Assert.Equal("{ total: 42, }", response.JsonPayload);
        }

        // ---- StreamAsync ----

        [Fact]
        public async Task StreamAsync_SimulatedChunks_PreserveOrderAndEndWithFinal()
        {
            const string content = "abcdefghijklmnopqrstuvwxyz";
            var adapter = new ZeroAgentAiClientAdapter(new FakeLlmClient(content), null, new ZeroAgentAiClientOptions { StreamChunkSize = 5 });
            var chunks = new List<ZeroAiStreamChunk>();

            var response = await adapter.StreamAsync(Request("go"), chunks.Add);

            Assert.Equal(7, chunks.Count);
            Assert.Equal(new[] { "abcde", "fghij", "klmno", "pqrst", "uvwxy", "z", "" }, chunks.Select(c => c.DeltaText).ToArray());
            Assert.All(chunks.Take(6), c => Assert.False(c.IsFinal));
            Assert.True(chunks[6].IsFinal);
            Assert.Equal(content, string.Concat(chunks.Select(c => c.DeltaText)));
            Assert.Equal(content, response.Content);
        }

        [Fact]
        public async Task StreamAsync_CancelledMidStream_ThrowsAndStopsEmitting()
        {
            using var cts = new CancellationTokenSource();
            var adapter = new ZeroAgentAiClientAdapter(new FakeLlmClient(new string('x', 100)), null, new ZeroAgentAiClientOptions { StreamChunkSize = 10 });
            var chunks = new List<ZeroAiStreamChunk>();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => adapter.StreamAsync(Request("go"), chunk =>
            {
                chunks.Add(chunk);
                if (chunks.Count == 2) cts.Cancel();
            }, cts.Token));

            Assert.Equal(2, chunks.Count);
            Assert.DoesNotContain(chunks, c => c.IsFinal);
        }

        [Fact]
        public async Task StreamAsync_PreCancelledToken_Throws()
        {
            var llm = new FakeLlmClient("x");
            var adapter = new ZeroAgentAiClientAdapter(llm);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                adapter.StreamAsync(Request("go"), _ => { }, new CancellationToken(canceled: true)));
            Assert.Empty(llm.Prompts);
        }

        [Fact]
        public async Task StreamAsync_NativeStreamer_ForwardsDeltasAndAccumulatesContent()
        {
            var llm = new FakeLlmClient("must not be called");
            string? streamedPrompt = null;
            var options = new ZeroAgentAiClientOptions
            {
                DefaultModel = "native",
                NativeStreamer = async (prompt, emit, ct) =>
                {
                    streamedPrompt = prompt;
                    foreach (var token in new[] { "Hel", "lo", ", ", "world" })
                    {
                        ct.ThrowIfCancellationRequested();
                        emit(token);
                        await Task.Yield();
                    }
                }
            };
            var adapter = new ZeroAgentAiClientAdapter(llm, null, options);
            var chunks = new List<ZeroAiStreamChunk>();

            var response = await adapter.StreamAsync(new ZeroAiRequest { Prompt = "greet", SystemPrompt = "SYS" }, chunks.Add);

            Assert.Empty(llm.Prompts);
            Assert.NotNull(streamedPrompt);
            Assert.Contains("SYS", streamedPrompt);
            Assert.Contains("greet", streamedPrompt);
            Assert.Equal(new[] { "Hel", "lo", ", ", "world", "" }, chunks.Select(c => c.DeltaText).ToArray());
            Assert.True(chunks.Last().IsFinal);
            Assert.Equal(1, chunks.Count(c => c.IsFinal));
            Assert.Equal("Hello, world", response.Content);
            Assert.Equal("native", response.Model);
            Assert.Equal(("Hello, world".Length + 3) / 4, response.OutputTokens);
        }

        [Fact]
        public async Task StreamAsync_NullCallback_Throws()
        {
            var adapter = new ZeroAgentAiClientAdapter(new FakeLlmClient("x"));
            await Assert.ThrowsAsync<ArgumentNullException>(() => adapter.StreamAsync(Request("go"), null!));
        }

        // ---- GenerateEmbeddingAsync ----

        [Fact]
        public async Task GenerateEmbeddingAsync_WithEmbedder_ReturnsDeterministicVector()
        {
            var embedder = new FastTextEmbedder(64);
            var adapter = new ZeroAgentAiClientAdapter(new FakeLlmClient("x"), embedder);

            float[] first = await adapter.GenerateEmbeddingAsync("industrial inventory");
            float[] second = await adapter.GenerateEmbeddingAsync("industrial inventory");

            Assert.Equal(64, first.Length);
            Assert.Equal(first, second);
            Assert.Equal(embedder.Embed("industrial inventory"), first);
        }

        [Fact]
        public async Task GenerateEmbeddingAsync_WithoutEmbedder_ThrowsInvalidOperation()
        {
            var adapter = new ZeroAgentAiClientAdapter(new FakeLlmClient("x"));
            await Assert.ThrowsAsync<InvalidOperationException>(() => adapter.GenerateEmbeddingAsync("text"));
        }

        [Fact]
        public async Task GenerateEmbeddingAsync_Cancelled_Throws()
        {
            var adapter = new ZeroAgentAiClientAdapter(new FakeLlmClient("x"), new FastTextEmbedder(16));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                adapter.GenerateEmbeddingAsync("text", null, new CancellationToken(canceled: true)));
        }

        // ---- ZeroAiClientLlmAdapter (reverse direction) ----

        [Fact]
        public async Task ZeroAiClientLlmAdapter_ForwardsPromptSystemPromptAndModel()
        {
            var llm = new FakeLlmClient(prompt => "echo:" + prompt.Length.ToString());
            var aiClient = new ZeroAgentAiClientAdapter(llm);
            var reverse = new ZeroAiClientLlmAdapter(aiClient, "reverse-model", "Reverse system prompt.");

            string result = await reverse.CompleteAsync("Reverse user prompt.");

            string prompt = Assert.Single(llm.Prompts);
            Assert.Contains("Reverse system prompt.", prompt);
            Assert.Contains("Reverse user prompt.", prompt);
            Assert.Equal("echo:" + prompt.Length.ToString(), result);
        }

        [Fact]
        public void ZeroAiClientLlmAdapter_NullClient_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new ZeroAiClientLlmAdapter(null!));
        }
    }
}
