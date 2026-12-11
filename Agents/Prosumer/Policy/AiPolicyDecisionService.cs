using Microsoft.Extensions.AI;
using ProsumerAuctionPlatform.Constants;
using ProsumerAuctionPlatform.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace ProsumerAuctionPlatform.Agents.Prosumer.Policy
{
    /// <summary>
    /// Policy decision service that delegates to an LLM via an OpenAI-compatible API.
    /// <para>
    /// The model receives the <see cref="DecisionContext"/> as a structured JSON user message
    /// and must return a JSON object matching <see cref="AiDecisionResponse"/>.
    /// On any network error, timeout, or parse failure the <see cref="DefaultDecision"/>
    /// (deterministic fallback) is returned and a warning is logged.
    /// </para>
    /// <para>
    /// The <see cref="PolicyGuardrailValidator"/> in <c>ProsumerAgent</c> additionally
    /// validates every result before it reaches the settlement chain.
    /// </para>
    /// </summary>
    internal sealed class AiPolicyDecisionService : IPolicyDecisionService, IDisposable
    {
        private static readonly JsonSerializerOptions JsonOpts = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition      = JsonIgnoreCondition.WhenWritingNull,
        };

        // System prompt loaded once from the embedded resource file selected by AiPolicyOptions.PromptName.
        private readonly string _systemPrompt;

        private static string LoadSystemPrompt(string promptName)
        {
            var assembly = Assembly.GetExecutingAssembly();
            string resourceName = $"ProsumerAuctionPlatform.Resources.Prompts.{promptName}.md";
            using var stream = assembly.GetManifestResourceStream(resourceName)
                ?? throw new InvalidOperationException(
                    $"Embedded prompt resource '{resourceName}' not found. " +
                    $"Ensure Resources/Prompts/{promptName}.md exists and is marked EmbeddedResource.");
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }

        private readonly IChatClient _chatClient;
        private readonly AiPolicyOptions _options;
        private readonly IPolicyDecisionService _fallback;

        private static readonly DecisionResult FallbackDecision = new DecisionResult
        {
            SurplusChannelOrder = new[] { AgentRoles.Battery, AgentRoles.Grid },
            DeficitChannelOrder = new[] { AgentRoles.Battery, AgentRoles.Grid },
        };

        public DecisionResult DefaultDecision => FallbackDecision;

        public AiPolicyDecisionService(
            IChatClient chatClient,
            AiPolicyOptions options,
            IPolicyDecisionService fallback)
        {
            _chatClient = chatClient ?? throw new ArgumentNullException(nameof(chatClient));
            _options    = options    ?? throw new ArgumentNullException(nameof(options));
            _fallback   = fallback   ?? throw new ArgumentNullException(nameof(fallback));
            _systemPrompt = LoadSystemPrompt(options.PromptName);
        }

        public DecisionResult Decide(DecisionContext context)
        {
            // Run the async call synchronously — ActressMas agents are single-threaded per agent.
            try
            {
                return DecideAsync(context).GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                Serilog.Log.Warning(ex,
                    "AI policy call failed for prosumer {ProsumerId} — using deterministic fallback",
                    context.ProsumerId);
                return _fallback.DefaultDecision;
            }
        }

        private async Task<DecisionResult> DecideAsync(DecisionContext context)
        {
            string contextJson = JsonSerializer.Serialize(new
            {
                prosumerId          = context.ProsumerId,
                hasBattery          = context.HasBattery,
                hasGenerator        = context.HasGenerator,
                hasLoad             = context.HasLoad,
                pendingSurplusEnergy = context.PendingSurplusEnergy,
                pendingDeficitEnergy = context.PendingDeficitEnergy,
                batterySOC          = context.BatterySOC,
                gridBuyPrice        = context.GridBuyPrice,
                gridSellPrice       = context.GridSellPrice,
                simulationTime      = context.SimulationTime,
            });

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));

            var messages = new List<ChatMessage>
            {
                new ChatMessage(ChatRole.System, _systemPrompt),
                new ChatMessage(ChatRole.User, contextJson),
            };

            var chatOptions = new ChatOptions
            {
                MaxOutputTokens = _options.MaxTokens,
                Temperature     = _options.Temperature,
            };

            Serilog.Log.Debug(
                "AI policy request for prosumer {ProsumerId} — model {Model}, endpoint {Endpoint}, context {ContextJson}",
                context.ProsumerId, _options.Model, _options.Endpoint, contextJson);

            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            var response = await _chatClient.GetResponseAsync(messages, chatOptions, cts.Token);
            stopwatch.Stop();

            string raw = response.Text?.Trim() ?? string.Empty;

            Serilog.Log.Debug(
                "AI policy response for prosumer {ProsumerId} — elapsed {ElapsedMs}ms, " +
                "finish_reason {FinishReason}, usage {InputTokens}/{OutputTokens} tokens, " +
                "model_id {ModelId}, raw {RawResponse}",
                context.ProsumerId,
                stopwatch.ElapsedMilliseconds,
                response.FinishReason?.Value ?? "unknown",
                response.Usage?.InputTokenCount,
                response.Usage?.OutputTokenCount,
                response.ModelId ?? _options.Model,
                raw);

            // Strip markdown code fences if the model wraps the JSON (common with some providers).
            if (raw.StartsWith("```"))
            {
                int start = raw.IndexOf('{');
                int end   = raw.LastIndexOf('}');
                if (start >= 0 && end > start)
                    raw = raw.Substring(start, end - start + 1);
            }

            var parsed = JsonSerializer.Deserialize<AiDecisionResponse>(raw, JsonOpts);

            if (parsed?.SurplusChannelOrder == null || parsed.DeficitChannelOrder == null)
            {
                Serilog.Log.Warning(
                    "AI policy returned unparseable response for prosumer {ProsumerId}: {Raw} — using fallback",
                    context.ProsumerId, raw);
                return _fallback.DefaultDecision;
            }

            return new DecisionResult
            {
                SurplusChannelOrder = parsed.SurplusChannelOrder,
                DeficitChannelOrder = parsed.DeficitChannelOrder,
            };
        }

        public void Dispose() => (_chatClient as IDisposable)?.Dispose();

        // ── Response schema ─────────────────────────────────────────────────────

        private sealed class AiDecisionResponse
        {
            [JsonPropertyName("surplusChannelOrder")]
            public List<string>? SurplusChannelOrder { get; set; }

            [JsonPropertyName("deficitChannelOrder")]
            public List<string>? DeficitChannelOrder { get; set; }
        }
    }
}
