namespace DocReader.Api.Data;

// A saved extraction, looked up by the file's SHA-256 hash.
// Sample files are saved at startup so they never need the model.
// Demo uploads are saved too, and cleared by the nightly demo reset.
// Real users' uploads are never saved here, so their data is not kept after they delete it.
public class SavedResult
{
    public int Id { get; set; }
    public string FileHash { get; set; } = "";
    public string DataJson { get; set; } = "{}";
    public bool IsSample { get; set; }
    public DateTime CreatedAt { get; set; }
}
