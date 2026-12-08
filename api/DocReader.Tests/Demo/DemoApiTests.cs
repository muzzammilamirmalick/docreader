using System.Net;
using System.Net.Http.Json;
using DocReader.Api.Data;
using DocReader.Api.Demo;
using DocReader.Api.Dtos;
using DocReader.Api.Models;
using DocReader.Tests.Api;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace DocReader.Tests.Demo;

public class DemoApiTests : IClassFixture<ApiTests.Factory>
{
    private readonly ApiTests.Factory _factory;

    public DemoApiTests(ApiTests.Factory factory) => _factory = factory;

    private HttpClient NewBrowser() =>
        _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });

    [Fact]
    public async Task Try_the_demo_signs_in_with_sample_data_ready()
    {
        var browser = NewBrowser();

        var start = await browser.PostAsync("/api/demo/start", null);
        var me = await browser.GetFromJsonAsync<Me>("/api/auth/me");
        var documents = await browser.GetFromJsonAsync<List<DocumentSummary>>("/api/documents", AppJson.Options);

        Assert.Equal(HttpStatusCode.OK, start.StatusCode);
        Assert.True(me!.IsDemo);
        Assert.Equal(7, documents!.Count);
        Assert.Contains(documents, d => d.FileName == "maplewood-invoice-reminder.pdf" && d.FlagCount == 1);
    }

    [Fact]
    public async Task Each_visitor_gets_their_own_account()
    {
        var first = NewBrowser();
        var second = NewBrowser();
        await first.PostAsync("/api/demo/start", null);
        await second.PostAsync("/api/demo/start", null);

        var firstMe = await first.GetFromJsonAsync<Me>("/api/auth/me");
        var secondMe = await second.GetFromJsonAsync<Me>("/api/auth/me");

        Assert.NotEqual(firstMe!.Email, secondMe!.Email);
    }

    [Fact]
    public async Task Uploading_a_sample_uses_the_saved_result_without_the_model()
    {
        var browser = NewBrowser();
        await browser.PostAsync("/api/demo/start", null);
        byte[] sample = await browser.GetByteArrayAsync("/api/demo/samples/bluefin-cafe-receipt.png");
        int callsBefore = _factory.Ai.ExtractCalls;

        var form = new MultipartFormDataContent { { new ByteArrayContent(sample), "file", "receipt.png" } };
        var response = await browser.PostAsync("/api/documents", form);
        var detail = await response.Content.ReadFromJsonAsync<DocumentDetail>(AppJson.Options);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("Bluefin Cafe", detail!.Data.Invoice!.Vendor);
        Assert.Contains(detail.Flags, f => f.Check == "duplicate-invoice");
        Assert.Equal(callsBefore, _factory.Ai.ExtractCalls);
    }

    [Theory]
    [InlineData("../appsettings.json")]
    [InlineData("not-a-sample.pdf")]
    public async Task Only_listed_samples_can_be_downloaded(string name)
    {
        var response = await NewBrowser().GetAsync($"/api/demo/samples/{Uri.EscapeDataString(name)}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Nightly_reset_removes_demo_accounts_and_keeps_real_ones()
    {
        var demo = NewBrowser();
        await demo.PostAsync("/api/demo/start", null);

        var real = NewBrowser();
        var login = new { email = $"{Guid.NewGuid():N}@example.com", password = "Test-password-1" };
        await real.PostAsJsonAsync("/api/auth/register", login);

        using (var scope = _factory.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<DemoReset>().RunAsync(default);

        using var check = _factory.Services.CreateScope();
        var db = check.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.DoesNotContain(db.Users, u => u.Email!.EndsWith("@" + DemoAccounts.Domain));
        Assert.Contains(db.Users, u => u.Email == login.email);
        Assert.Equal(7, db.SavedResults.Count(r => r.IsSample));
        Assert.Empty(db.Documents);
    }

    private record Me(string Email, bool IsDemo);
}
