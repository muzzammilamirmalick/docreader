namespace DocReader.Api.Ai;

// Bound from the "Anthropic" section of configuration.
// The key comes from user-secrets locally and from app settings in Azure, never from the repo.
public class AnthropicOptions
{
    public string? ApiKey { get; set; }
    public string Model { get; set; } = "claude-opus-5-5";
    public int MaxTokens { get; set; } = 16000;
}
