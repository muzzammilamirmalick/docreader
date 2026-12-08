using System.Security.Cryptography;
using System.Text.Json;
using DocReader.Api.Models;

namespace DocReader.Api.Demo;

// One sample document: the file in samples/ plus the result the extractor gives for it.
public record DemoSample(string FileName, string ContentType, string Description, int DaysAgo, DocumentData Data);

// Reads the sample files and their saved results, which are copied next to the app at build time.
public class DemoSamples
{
    private readonly string _folder = Path.Combine(AppContext.BaseDirectory, "Demo");

    public IReadOnlyList<DemoSample> All { get; }

    public DemoSamples()
    {
        string json = File.ReadAllText(Path.Combine(_folder, "sample-results.json"));
        All = JsonSerializer.Deserialize<List<DemoSample>>(json, AppJson.Options) ?? [];
    }

    public DemoSample? Find(string fileName) =>
        All.FirstOrDefault(s => s.FileName.Equals(fileName, StringComparison.OrdinalIgnoreCase));

    // Only names from our own list are read, so a request cannot reach other files on disk.
    public byte[] ReadFile(DemoSample sample) =>
        File.ReadAllBytes(Path.Combine(_folder, "files", sample.FileName));

    public static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));
}
