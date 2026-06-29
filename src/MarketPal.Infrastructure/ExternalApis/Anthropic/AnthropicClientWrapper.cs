using System.Text.Json;
using Anthropic.Models.Messages;
using Microsoft.Extensions.Configuration;
using IAppAnthropicClient = MarketPal.Application.Common.Interfaces.IAnthropicClient;
using SdkClient = Anthropic.AnthropicClient;

namespace MarketPal.Infrastructure.ExternalApis.Anthropic;

/// <summary>
/// Wraps the official <c>Anthropic</c> NuGet SDK so the Application layer
/// can request structured (tool_use) generations without taking a direct
/// dependency on the SDK.
/// </summary>
public class AnthropicClientWrapper : IAppAnthropicClient
{
    private const int MaxTokens = 4096 * 2;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly SdkClient _sdkClient;
    private readonly string _model;
    private readonly string _translationModel;

    public AnthropicClientWrapper(IConfiguration configuration)
    {
        var apiKey = configuration["Anthropic:ApiKey"]
                     ?? throw new InvalidOperationException("Anthropic:ApiKey is not configured.");
        _model = configuration["Anthropic:Model"] ?? "claude-sonnet-4-6";
        _translationModel = configuration["Anthropic:TranslationModel"] ?? "claude-haiku-4-5";

        // The SDK's own Timeout does NOT override the underlying HttpClient's default 100s —
        // we have to provide an HttpClient with the longer timeout explicitly. A tool_use call
        // generating up to 16k tokens over a large input payload can take 60-120s.
        var httpClient = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        _sdkClient = new SdkClient
        {
            ApiKey = apiKey,
            HttpClient = httpClient,
            Timeout = TimeSpan.FromMinutes(5)
        };
    }

    public async Task<TResponse> GenerateStructuredAsync<TResponse>(
        string systemPrompt,
        string userMessage,
        string toolName,
        string toolDescription,
        object inputSchema,
        MarketPal.Application.Common.Interfaces.AiModelTier tier = MarketPal.Application.Common.Interfaces.AiModelTier.Default,
        CancellationToken ct = default)
    {
        var schema = BuildInputSchema(inputSchema);

        var model = tier == MarketPal.Application.Common.Interfaces.AiModelTier.Cheap ? _translationModel : _model;

        var parameters = new MessageCreateParams
        {
            MaxTokens = MaxTokens,
            Model = model,
            System = systemPrompt,
            Messages =
            [
                new MessageParam { Role = "user", Content = userMessage }
            ],
            Tools =
            [
                new Tool
                {
                    Name = toolName,
                    Description = toolDescription,
                    InputSchema = schema
                }
            ],
            ToolChoice = new ToolChoiceTool { Name = toolName }
        };

        var response = await _sdkClient.Messages.Create(parameters, cancellationToken: ct);

        // Fail loud on truncation — silent partial JSON is the worst failure mode.
        // The tool_use input gets cut off mid-output and the deserialiser leaves
        // required fields null without raising any error.
        if (response.StopReason == "max_tokens")
            throw new InvalidOperationException(
                $"Anthropic response was truncated (stop_reason=max_tokens, " +
                $"output_tokens={response.Usage?.OutputTokens}/{MaxTokens}). " +
                $"Reduce input size or split the request.");

        var toolUseBlock = response.Content
            .Select(b => b.Value as ToolUseBlock)
            .FirstOrDefault(b => b is not null && b.Name == toolName);

        if (toolUseBlock is null)
            throw new InvalidOperationException(
                $"Anthropic response did not contain expected tool_use block '{toolName}'.");

        // ToolUseBlock.Input is IReadOnlyDictionary<string, JsonElement>.
        // Re-serialise to JSON and deserialise into the typed response.
        var inputJson = JsonSerializer.Serialize(toolUseBlock.Input, JsonOptions);

        return JsonSerializer.Deserialize<TResponse>(inputJson, JsonOptions)
               ?? throw new InvalidOperationException("Failed to deserialize tool_use input.");
    }

    /// <summary>
    /// Converts a plain anonymous-object schema into the SDK's typed <see cref="InputSchema"/>.
    /// We round-trip via JSON: the caller hands us <c>{ type, properties, required }</c>;
    /// we split that into <c>Properties</c> (Dictionary&lt;string, JsonElement&gt;) and <c>Required</c>.
    /// </summary>
    private static InputSchema BuildInputSchema(object schema)
    {
        var json = JsonSerializer.SerializeToElement(schema, JsonOptions);

        var properties = new Dictionary<string, JsonElement>();
        if (json.TryGetProperty("properties", out var propsElement) && propsElement.ValueKind == JsonValueKind.Object)
        {
            foreach (var prop in propsElement.EnumerateObject())
                properties[prop.Name] = prop.Value;
        }

        var required = new List<string>();
        if (json.TryGetProperty("required", out var reqElement) && reqElement.ValueKind == JsonValueKind.Array)
        {
            foreach (var r in reqElement.EnumerateArray())
                if (r.ValueKind == JsonValueKind.String) required.Add(r.GetString()!);
        }

        return new InputSchema
        {
            Properties = properties,
            Required = required
        };
    }
}
