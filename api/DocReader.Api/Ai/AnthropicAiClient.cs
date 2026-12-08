using System.Text.Json;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Messages;
using Microsoft.Extensions.Options;

namespace DocReader.Api.Ai;

public class AnthropicAiClient(IOptions<AnthropicOptions> options, ILogger<AnthropicAiClient> logger) : IAiClient
{
    private readonly AnthropicOptions _options = options.Value;

    // Created on first use so the app can still start without a key (for tests and local UI work).
    private AnthropicClient? _client;

    public Task<string> ExtractAsync(string? text, IReadOnlyList<AiImage> images, CancellationToken cancellationToken)
    {
        var content = new List<ContentBlockParam>();

        foreach (var image in images)
        {
            content.Add(new ImageBlockParam
            {
                Source = new Base64ImageSource
                {
                    Data = Convert.ToBase64String(image.Bytes),
                    MediaType = image.MediaType == "image/png" ? MediaType.ImagePng : MediaType.ImageJpeg
                }
            });
        }

        content.Add(new TextBlockParam
        {
            Text = text is null
                ? "Read the document in the image(s) above."
                : "Here is the text of the document:\n\n" + text
        });

        return SendAsync(Prompts.Extraction, content, Schemas.Extraction, cancellationToken);
    }

    public Task<string> CategorizeAsync(
        IReadOnlyList<string> descriptions, IReadOnlyList<string> categories, CancellationToken cancellationToken)
    {
        // Only the descriptions are sent. Amounts, dates and balances stay on our side.
        string request = JsonSerializer.Serialize(new { categories, descriptions });
        var content = new List<ContentBlockParam> { new TextBlockParam { Text = request } };

        return SendAsync(Prompts.Categorize, content, Schemas.Categories, cancellationToken);
    }

    private async Task<string> SendAsync(
        string system, List<ContentBlockParam> content, Dictionary<string, JsonElement> schema,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_options.ApiKey))
            throw new AiException("Anthropic:ApiKey is not set. See the README for how to add it.");

        _client ??= new AnthropicClient { ApiKey = _options.ApiKey };

        var parameters = new MessageCreateParams
        {
            Model = _options.Model,
            MaxTokens = _options.MaxTokens,
            System = system,
            Messages = [new UserMessageParam { Content = content }],
            OutputConfig = new OutputConfig { Format = new JsonOutputFormat { Schema = schema } }
        };

        Message response;
        try
        {
            response = await _client.Messages.Create(parameters, cancellationToken);
        }
        catch (AnthropicApiException ex)
        {
            // Log the status only. The request body holds document text and must not end up in logs.
            logger.LogWarning("Model request failed with status {Status}", ex.StatusCode);
            throw new AiException("The model request failed.", ex);
        }

        if (response.StopReason == "refusal")
            throw new AiException("The model declined to read this document.");

        if (response.StopReason == "max_tokens")
            throw new AiException("The document was too long to read in one go.");

        return string.Concat(response.Content
            .Select(block => block.Value)
            .OfType<TextBlock>()
            .Select(block => block.Text));
    }
}
