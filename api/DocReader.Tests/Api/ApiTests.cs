using System.Net;
using System.Net.Http.Json;
using DocReader.Api.Ai;
using DocReader.Api.Dtos;
using DocReader.Api.Models;
using DocReader.Tests.Fakes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace DocReader.Tests.Api;

// Starts the whole API in memory with a fake model and a throwaway SQLite file.
public class ApiTests : IClassFixture<ApiTests.Factory>
{
    public class Factory : WebApplicationFactory<Program>
    {
        public FakeAiClient Ai { get; } = new();
        private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"docreader-test-{Guid.NewGuid()}.db");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting("ConnectionStrings:Default", $"Data Source={_dbPath}");
            builder.UseSetting("RateLimits:UploadsPerMinute", "3");
            builder.ConfigureServices(services => services.AddSingleton<IAiClient>(Ai));
        }
    }

    private readonly Factory _factory;

    public ApiTests(Factory factory) => _factory = factory;

    private async Task<HttpClient> SignedInClient()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        string email = $"{Guid.NewGuid():N}@example.com";
        var login = new { email, password = "Test-password-1" };

        (await client.PostAsJsonAsync("/api/auth/register", login)).EnsureSuccessStatusCode();
        (await client.PostAsJsonAsync("/api/auth/login?useCookies=true", login)).EnsureSuccessStatusCode();
        return client;
    }

    private static MultipartFormDataContent FileForm(byte[] bytes, string name)
    {
        var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(bytes), "file", name);
        form.Add(new StringContent("false"), "keepFile");
        return form;
    }

    [Fact]
    public async Task Documents_need_a_login()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/documents");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Unknown_api_path_is_not_found()
    {
        var response = await _factory.CreateClient().GetAsync("/api/does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Upload_returns_extracted_fields_and_flags()
    {
        var client = await SignedInClient();
        _factory.Ai.QueueAnswer(SampleJson.Invoice.Replace("\"total\": 113.00", "\"total\": 120.00"));

        var response = await client.PostAsync("/api/documents", FileForm(TestPdfs.WithText("Invoice MW-1042 from Maplewood Paper"), "invoice.pdf"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var detail = await response.Content.ReadFromJsonAsync<DocumentDetail>(AppJson.Options);
        Assert.Equal("Maplewood Paper Co.", detail!.Data.Invoice!.Vendor);
        Assert.Equal("total", Assert.Single(detail.Flags).Check);
    }

    [Fact]
    public async Task Renamed_file_is_rejected_by_content()
    {
        var client = await SignedInClient();
        byte[] notAPdf = "MZ pretending to be a pdf"u8.ToArray();

        var response = await client.PostAsync("/api/documents", FileForm(notAPdf, "invoice.pdf"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Another_user_cannot_open_my_document()
    {
        var alice = await SignedInClient();
        var bob = await SignedInClient();
        _factory.Ai.QueueAnswer(SampleJson.Statement);
        var upload = await alice.PostAsync("/api/documents", FileForm(TestPdfs.WithText("Northern Lakes Credit Union statement"), "april.pdf"));
        var detail = await upload.Content.ReadFromJsonAsync<DocumentDetail>(AppJson.Options);

        var response = await bob.GetAsync($"/api/documents/{detail!.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Uploads_are_rate_limited()
    {
        var client = await SignedInClient();
        byte[] junk = "not a real file"u8.ToArray();

        var statuses = new List<HttpStatusCode>();
        for (int i = 0; i < 4; i++)
            statuses.Add((await client.PostAsync("/api/documents", FileForm(junk, "x.pdf"))).StatusCode);

        Assert.Equal(HttpStatusCode.TooManyRequests, statuses.Last());
    }
}
