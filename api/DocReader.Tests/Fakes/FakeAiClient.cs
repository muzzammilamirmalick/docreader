using DocReader.Api.Ai;

namespace DocReader.Tests.Fakes;

// Stands in for the real model. Each call returns the next queued answer,
// and we record what was sent so tests can check it.
public class FakeAiClient : IAiClient
{
    private readonly Queue<string> _extractAnswers = new();

    public List<string?> SentTexts { get; } = [];
    public List<IReadOnlyList<AiImage>> SentImages { get; } = [];
    public List<IReadOnlyList<string>> SentDescriptions { get; } = [];
    public string CategoryAnswer { get; set; } = """{ "categories": [] }""";
    public bool FailNextCall { get; set; }

    public int ExtractCalls => SentTexts.Count;

    public FakeAiClient QueueAnswer(string json)
    {
        _extractAnswers.Enqueue(json);
        return this;
    }

    public Task<string> ExtractAsync(string? text, IReadOnlyList<AiImage> images, CancellationToken cancellationToken)
    {
        if (FailNextCall)
            throw new AiException("Simulated outage");

        SentTexts.Add(text);
        SentImages.Add(images);
        return Task.FromResult(_extractAnswers.Count > 0 ? _extractAnswers.Dequeue() : "not json");
    }

    public Task<string> CategorizeAsync(
        IReadOnlyList<string> descriptions, IReadOnlyList<string> categories, CancellationToken cancellationToken)
    {
        SentDescriptions.Add(descriptions);
        return Task.FromResult(CategoryAnswer);
    }
}
