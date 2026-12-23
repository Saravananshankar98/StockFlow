using StockFlow;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Cryptography;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using System.Text;

[ApiController, Route("api/v1/auth"), EnableRateLimiting("auth")]
public class Auth(Database db, UserManager<Account> users, SignInManager<Account> sign, SymmetricSecurityKey key, IWebHostEnvironment env, IConfiguration config) : ControllerBase
{
    public record Login(string Email, string Password);
    static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    [HttpGet("me"), Authorize]
    public async Task<object> Me()
    {
        var user = (await users.GetUserAsync(User))!;
        return new { user.Email, user.DisplayName, role = (await users.GetRolesAsync(user)).Single() };
    }
    [HttpPost("login"), HttpPost("refresh"), HttpPost("logout"), HttpPost("demo")]
    public async Task<IActionResult> Authenticate([FromBody] Login? login, CancellationToken ct)
    {
        if (Request.Headers["X-StockFlow"] != "1") return Forbid();
        var action = Request.Path.Value!.Split('/').Last();
        var cookie = new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Strict, Secure = !env.IsDevelopment() || Request.IsHttps, Path = "/api/v1/auth", MaxAge = TimeSpan.FromDays(7) };
        Account? user;
        if (action == "login")
        {
            if (config.GetValue<bool>("PublicDemo") && !config.GetValue<bool>("EnableAdminLogin")) return Forbid();
            if (login == null) return BadRequest();
            user = await users.FindByEmailAsync(login.Email);
            if (user == null || !(await sign.CheckPasswordSignInAsync(user, login.Password, true)).Succeeded) return Unauthorized();
        }
        else if (action == "demo")
        {
            if (!env.IsDevelopment() && !config.GetValue<bool>("PublicDemo")) return Forbid();
            user = await users.FindByEmailAsync("viewer@stockflow.demo");
            if (user == null || !await users.IsInRoleAsync(user, "Viewer")) return Forbid();
        }
        else
        {
            var digest = Hash(Request.Cookies["refresh"] ?? "");
            var session = await db.Set<Session>().SingleOrDefaultAsync(s => s.Digest == digest, ct);
            if (session != null) db.Remove(session);
            if (action == "logout") { Response.Cookies.Delete("refresh", cookie); await db.SaveChangesAsync(ct); return NoContent(); }
            if (session == null || session.Expires <= DateTime.UtcNow) return Unauthorized();
            user = await users.FindByIdAsync(session.UserId);
        }
        if (user?.Active != true) return Unauthorized();
        var role = (await users.GetRolesAsync(user)).Single();
        if (!DemoAccess.Allows(config, user.Email, role)) return Forbid();
        var jwt = new JwtSecurityToken("StockFlow", "StockFlow", [new(ClaimTypes.NameIdentifier, user.Id), new(ClaimTypes.Name, user.Email!), new(ClaimTypes.Role, role), new("stamp", user.SecurityStamp!)], expires: DateTime.UtcNow.AddMinutes(10), signingCredentials: new(key, SecurityAlgorithms.HmacSha256));
        var raw = Convert.ToHexString(RandomNumberGenerator.GetBytes(48));
        db.Add(new Session { UserId = user.Id, Digest = Hash(raw), Expires = DateTime.UtcNow.AddDays(7) });
        await db.SaveChangesAsync(ct);
        Response.Cookies.Append("refresh", raw, cookie);
        return Ok(new { token = new JwtSecurityTokenHandler().WriteToken(jwt), user.Email, user.DisplayName, role });
    }
}
