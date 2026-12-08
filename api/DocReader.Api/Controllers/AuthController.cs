using DocReader.Api.Demo;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace DocReader.Api.Controllers;

// Register and login come from MapIdentityApi in Program.cs.
// These two fill the gaps the React app needs.
[ApiController]
[Route("api/auth")]
public class AuthController(SignInManager<IdentityUser> signInManager) : ControllerBase
{
    [Authorize]
    [HttpGet("me")]
    public object Me() => new { email = User.Identity?.Name, isDemo = DemoAccounts.IsDemo(User.Identity?.Name) };

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return NoContent();
    }
}
