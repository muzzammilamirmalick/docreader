using System.Text.Json;
using DocReader.Api.Data;
using DocReader.Api.Models;
using DocReader.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace DocReader.Api.Demo;

public class DemoSeeder(AppDbContext db, DemoSamples samples, DocumentService documents)
{
    // Saves each sample's result under its file hash, so uploading a sample never calls the model.
    public async Task SaveSampleResultsAsync(CancellationToken cancellationToken)
    {
        foreach (var sample in samples.All)
        {
            string hash = DemoSamples.Hash(samples.ReadFile(sample));
            var existing = await db.SavedResults.FirstOrDefaultAsync(r => r.FileHash == hash, cancellationToken);

            if (existing is null)
            {
                existing = new SavedResult { FileHash = hash, CreatedAt = DateTime.UtcNow };
                db.SavedResults.Add(existing);
            }

            existing.IsSample = true;
            existing.DataJson = JsonSerializer.Serialize(sample.Data, AppJson.Options);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    // Gives a new demo visitor the full set of samples, in upload order,
    // so the duplicate invoice check has an earlier invoice to match.
    public async Task SeedUserAsync(string userId, CancellationToken cancellationToken)
    {
        foreach (var sample in samples.All)
        {
            await documents.AddPreparedAsync(
                userId,
                sample.FileName,
                sample.ContentType,
                sample.Data,
                samples.ReadFile(sample),
                DateTime.UtcNow.AddDays(-sample.DaysAgo),
                cancellationToken);
        }
    }
}
