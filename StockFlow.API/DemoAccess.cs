using Microsoft.AspNetCore.Identity;
using StockFlow;

public static class DemoAccess
{
    public const string Email = "admin@stockflow.demo";

    public static bool Allows(IConfiguration config, string? email, string? role)
    {
        if (!config.GetValue<bool>("PublicDemo")) return true;
        return role == "Viewer" || (role == "Admin" && config.GetValue<bool>("EnableAdminLogin")
            && string.Equals(email, Email, StringComparison.OrdinalIgnoreCase));
    }

    public static async Task Provision(IServiceProvider services, string password)
    {
        using var scope = services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<Account>>();
        if (await users.FindByEmailAsync(Email) != null) return;
        if (password.Length < 16) throw new InvalidOperationException("InitialAdminPassword requires at least 16 characters.");
        var db = scope.ServiceProvider.GetRequiredService<Database>();
        await using var tx = await db.Database.BeginTransactionAsync();
        var admin = new Account { Email = Email, UserName = Email, DisplayName = "Admin" };
        var result = await users.CreateAsync(admin, password);
        if (result.Succeeded) result = await users.AddToRoleAsync(admin, "Admin");
        if (!result.Succeeded) throw new InvalidOperationException("Admin setup failed: " +
            string.Join(", ", result.Errors.Select(e => e.Code)));
        await tx.CommitAsync();
    }
}
