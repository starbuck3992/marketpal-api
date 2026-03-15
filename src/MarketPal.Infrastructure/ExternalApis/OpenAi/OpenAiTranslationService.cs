using MarketPal.Application.Common.Interfaces;
using Microsoft.Extensions.Configuration;
using OpenAI.Chat;

namespace MarketPal.Infrastructure.ExternalApis.OpenAi;

public class OpenAiTranslationService : ITranslationService
{
    private readonly ChatClient _chatClient;

    public OpenAiTranslationService(IConfiguration configuration)
    {
        var apiKey = configuration["OpenAi:ApiKey"]
                     ?? throw new InvalidOperationException("OpenAi:ApiKey is not configured.");
        var model = configuration["OpenAi:Model"] ?? "gpt-4o-mini";

        _chatClient = new ChatClient(model, apiKey);
    }

    public async Task<string> TranslateToCzechAsync(string text, CancellationToken ct = default)
    {
        var messages = new List<ChatMessage>
        {
            new SystemChatMessage(
                "You are a professional translator specializing in finance and business. " +
                "Translate the following text from English to Czech. " +
                "Rules: " +
                "- Return only the translated text, nothing else. " +
                "- Preserve the original formatting and tone. " +
                "- Do NOT translate proper names (people, companies, products, brands). " +
                "- Do NOT translate abbreviations or ticker symbols (e.g. NYSE, NASDAQ, S&P 500, ETF, IPO, CEO, CFO, EPS, P/E, EBITDA). " +
                "- Keep financial terms that are commonly used in English in the Czech finance context (e.g. market cap, free cash flow, dividend yield)."),
            new UserChatMessage(text)
        };

        var response = await _chatClient.CompleteChatAsync(messages, cancellationToken: ct);

        return response.Value.Content[0].Text;
    }
}
