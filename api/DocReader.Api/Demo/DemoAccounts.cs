namespace DocReader.Api.Demo;

public class DemoOptions
{
    public bool Enabled { get; set; } = true;

    // 8:00 UTC is 3 or 4 in the morning in Toronto, when nobody is likely using the demo.
    public int ResetHourUtc { get; set; } = 8;
}

// Demo visitors get their own throwaway account on this made-up domain,
// so they never see each other's uploads and the nightly reset can find them.
public static class DemoAccounts
{
    public const string Domain = "demo.docreader.local";

    public static string NewEmail() => $"visitor-{Guid.NewGuid():N}"[..20] + "@" + Domain;

    public static bool IsDemo(string? email) =>
        email is not null && email.EndsWith("@" + Domain, StringComparison.OrdinalIgnoreCase);
}
