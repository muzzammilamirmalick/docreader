using DocReader.Api.Demo;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace DocReader.Api.Controllers;

[ApiController]
[Route("api/demo")]
public class DemoController(
    IOptions<DemoOptions> options,
    UserManager<IdentityUser> users,
    SignInManager<IdentityUser> signIn,
    DemoSeeder seeder,
    DemoSamples samples) : ControllerBase
{
    // Creates a fresh demo account with sample data and signs the visitor in. No sign up needed.
    [HttpPost("start")]
    [EnableRateLimiting(RateLimits.Demo)]
    public async Task<IActionResult> Start(CancellationToken cancellationToken)
    {
        if (!options.Value.Enabled)
            return NotFound();

        string email = DemoAccounts.NewEmail();
        var user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };

        // No password: this account can only be reached through this button.
        var result = await users.CreateAsync(user);
        if (!result.Succeeded)
            return Problem("Could not start the demo. Please try again.", statusCode: 500);

        await seeder.SeedUserAsync(user.Id, cancellationToken);
        await signIn.SignInAsync(user, isPersistent: false);

        return Ok(new { email, isDemo = true });
    }

    // The sample files, so visitors without their own documents can try an upload.
    [HttpGet("samples")]
    public IActionResult ListSamples()
    {
        if (!options.Value.Enabled)
            return NotFound();

        return Ok(samples.All.Select(s => new { s.FileName, s.Description }));
    }

    [HttpGet("samples/{fileName}")]
    public IActionResult GetSample(string fileName)
    {
        var sample = options.Value.Enabled ? samples.Find(fileName) : null;
        if (sample is null)
            return NotFound();

        return File(samples.ReadFile(sample), sample.ContentType, sample.FileName);
    }
}
