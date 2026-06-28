namespace MarketPal.Application.Common.Interfaces;

/// <summary>
/// Selects which configured Claude model a generation runs on, without leaking model names into the
/// Application layer. <see cref="Cheap"/> is for simple work like translation.
/// </summary>
public enum AiModelTier
{
    /// <summary>The primary generation model (config: <c>Anthropic:Model</c>).</summary>
    Default,

    /// <summary>A cheaper, faster model for simple work like translation (config: <c>Anthropic:TranslationModel</c>).</summary>
    Cheap
}

public interface IAnthropicClient
{
    /// <summary>
    /// Generates a structured response using Claude's tool_use mechanism.
    /// Forces Claude to invoke the named tool whose input_schema matches TResponse,
    /// guaranteeing the response shape.
    /// </summary>
    /// <param name="systemPrompt">Claude's role/instructions.</param>
    /// <param name="userMessage">The data Claude analyses.</param>
    /// <param name="toolName">Tool name (e.g. "submit_report").</param>
    /// <param name="toolDescription">Short description of the tool's purpose.</param>
    /// <param name="inputSchema">JSON Schema describing the expected response shape.</param>
    Task<TResponse> GenerateStructuredAsync<TResponse>(
        string systemPrompt,
        string userMessage,
        string toolName,
        string toolDescription,
        object inputSchema,
        AiModelTier tier = AiModelTier.Default,
        CancellationToken ct = default);
}
