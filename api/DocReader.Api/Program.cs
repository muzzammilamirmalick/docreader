using DocReader.Api;
using DocReader.Api.Ai;
using DocReader.Api.Categories;
using DocReader.Api.Checks;
using DocReader.Api.Data;
using DocReader.Api.Demo;
using DocReader.Api.Extraction;
using DocReader.Api.Models;
using DocReader.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

// SQLite on your machine, Azure SQL in production. Switch with Database:Provider.
string connectionString = config.GetConnectionString("Default") ?? "Data Source=docreader.db";
builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (config["Database:Provider"] == "SqlServer")
        options.UseSqlServer(connectionString);
    else
        options.UseSqlite(connectionString);
});

// Login with ASP.NET Core Identity. The React app signs in with a cookie.
builder.Services.AddAuthorization();
builder.Services
    .AddIdentityApiEndpoints<IdentityUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Lockout.MaxFailedAccessAttempts = 5;
    })
    .AddEntityFrameworkStores<AppDbContext>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    // Strict means the browser never sends the cookie from another site, which blocks CSRF.
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);

    // An API should answer 401 or 403, not redirect to a login page.
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

int uploadsPerMinute = config.GetValue("RateLimits:UploadsPerMinute", 10);
int demoStartsPerHour = config.GetValue("RateLimits:DemoStartsPerHour", 10);
builder.Services.AddRateLimiter(options =>
{
    options.AddUploadLimit(uploadsPerMinute);
    options.AddDemoLimit(demoStartsPerHour);
});

builder.Services.Configure<AnthropicOptions>(config.GetSection("Anthropic"));
builder.Services.AddSingleton<IAiClient, AnthropicAiClient>();
builder.Services.Configure<AiBudgetOptions>(config.GetSection("AiBudget"));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<AiBudget>();
builder.Services.AddSingleton<CheckRunner>();
builder.Services.AddScoped<IDocumentExtractor, ExtractionService>();
builder.Services.AddScoped<ITransactionCategorizer, TransactionCategorizer>();
builder.Services.AddScoped<DocumentService>();

// The one-click demo: sample data, saved results and a nightly reset.
builder.Services.Configure<DemoOptions>(config.GetSection("Demo"));
builder.Services.AddSingleton<DemoSamples>();
builder.Services.AddScoped<DemoSeeder>();
builder.Services.AddScoped<DemoReset>();
builder.Services.AddHostedService<DemoResetService>();

builder.Services.AddControllers()
    .AddJsonOptions(options => AppJson.Configure(options.JsonSerializerOptions));
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

var app = builder.Build();

// Creates the tables on first run. Fine for a project this size, see the README
// for why this is used instead of migrations.
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();

    // Sample files always have a saved result, so they work even when the AI limit is reached.
    await scope.ServiceProvider.GetRequiredService<DemoSeeder>().SaveSampleResultsAsync(CancellationToken.None);
}

if (app.Environment.IsDevelopment())
    app.MapOpenApi();
else
    app.UseHsts();

app.UseExceptionHandler();
app.UseSecurityHeaders();

// In production the built React app is served from wwwroot by this same server.
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapGroup("/api/auth").MapIdentityApi<IdentityUser>();
app.MapControllers();

// Unknown API paths should be a plain 404, not the React page.
app.Map("/api/{**rest}", () => Results.NotFound());

// Any other path is a React route, so send the app and let it decide what to show.
app.MapFallbackToFile("index.html");

app.Run();

// Lets the test project start the app with WebApplicationFactory.
public partial class Program;
