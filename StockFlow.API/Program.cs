using StockFlow;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.RateLimiting;
using Serilog;
using System.Security.Claims;

var settingsPath = Path.Combine(Directory.GetCurrentDirectory(), "appsettings.json");
using var settings = new ConfigurationManager();
settings.AddJsonFile(settingsPath, optional: true, reloadOnChange: false);
settings.AddEnvironmentVariables(prefix: "STOCKFLOW_");
var b = WebApplication.CreateBuilder(new WebApplicationOptions
{
    EnvironmentName = settings["Environment"] ?? Environments.Production
});
var config = b.Configuration;
config.Sources.Clear();
config.AddConfiguration(settings);
string Required(string name) => !string.IsNullOrWhiteSpace(config[name])
    ? config[name]! : throw new InvalidOperationException($"Set {name} in appsettings.json or a STOCKFLOW_ environment variable.");
b.WebHost.UseUrls(Required("Urls"));
var dev = b.Environment.IsDevelopment();
var sqlite = dev && config.GetValue<bool>("Local");
var postgres = !sqlite && !string.IsNullOrWhiteSpace(config.GetConnectionString("Postgres"));
var connection = Required(sqlite ? "ConnectionStrings:SQLite" :
    postgres ? "ConnectionStrings:Postgres" : "ConnectionStrings:Stock");
b.Host.UseSerilog((_, l) => l.MinimumLevel.Warning().WriteTo.Console());
var key = new SymmetricSecurityKey(Convert.FromBase64String(Required("JwtKey")));
if (key.KeySize < 256) throw new InvalidOperationException("JwtKey must contain at least 32 random bytes encoded as base64.");
b.Services.AddSingleton(key);
b.Services.AddDbContext<Database>(o =>
{
    if (sqlite) o.UseSqlite(connection);
    else if (postgres) o.UseNpgsql(connection);
    else o.UseSqlServer(connection, s => s.MigrationsAssembly("StockFlow.API"));
});
b.Services.AddIdentityCore<Account>().AddRoles<IdentityRole>().AddEntityFrameworkStores<Database>().AddSignInManager();
b.Services.AddAuthentication("Bearer").AddJwtBearer(o =>
{
    o.TokenValidationParameters = new() { ValidAudience = "StockFlow", ValidIssuer = "StockFlow", IssuerSigningKey = key, ValidateIssuerSigningKey = true, ClockSkew = TimeSpan.Zero };
    o.Events = new()
    {
        OnTokenValidated = async c =>
        {
            var u = c.HttpContext.RequestServices.GetRequiredService<UserManager<Account>>();
            var a = await u.GetUserAsync(c.Principal!);
            if (!DemoAccess.Allows(config, a?.Email, c.Principal!.FindFirstValue(ClaimTypes.Role))) c.Fail("Demo only");
            if (a?.Active != true || a.SecurityStamp != c.Principal!.FindFirstValue("stamp")) c.Fail("Expired");
        }
    };
});
b.Services.AddAuthorization();
b.Services.AddControllers();
b.Services.AddSwaggerGen();
b.Services.AddProblemDetails();
b.Services.AddRateLimiter(o => { o.RejectionStatusCode = 429; o.AddFixedWindowLimiter("auth", l => { l.PermitLimit = 60; l.Window = TimeSpan.FromMinutes(1); }); });
var origin = Required("Origin");
b.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(origin).AllowCredentials().AllowAnyHeader().AllowAnyMethod()));
var app = b.Build();
app.UseExceptionHandler(handler => handler.Run(async ctx =>
{
    var ex = ctx.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;
    var (code, msg) = ex switch
    {
        Rule r => (400, r.Message),
        OverflowException => (400, "Quantity outside range"),
        KeyNotFoundException => (404, "Record not found"),
        DbUpdateConcurrencyException => (409, "Record changed. Reload and retry."),
        DbUpdateException => (409, "Duplicate value or invalid reference."),
        _ => (500, "Unexpected server error")
    };
    await Results.Problem(statusCode: code, title: msg).ExecuteAsync(ctx);
}));
if (dev) { app.UseSwagger(); app.UseSwaggerUI(); }
else app.UseHttpsRedirection();
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication(); app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", async (Database db) => await db.Database.CanConnectAsync() ? Results.Ok() : Results.StatusCode(503));
if (sqlite || config.GetValue<bool>("Migrate"))
{
    using var scope = app.Services.CreateScope();
    var sp = scope.ServiceProvider;
    var db = sp.GetRequiredService<Database>();
    // Fresh demo databases only. The existing migrations target SQL Server.
    if (sqlite || postgres) await db.Database.EnsureCreatedAsync();
    else await db.Database.MigrateAsync();
    if (dev || config.GetValue<bool>("PublicDemo")) await Seed.Run(db, sp.GetRequiredService<UserManager<Account>>(), sp.GetRequiredService<RoleManager<IdentityRole>>(), dev ? config["DemoPassword"] : null);
}
if (config.GetValue<bool>("PublicDemo") && config.GetValue<bool>("EnableAdminLogin")
    && config["InitialAdminPassword"] is { Length: > 0 } initialPassword)
    await DemoAccess.Provision(app.Services, initialPassword);
app.Run();
