using StockFlow;
using Xunit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;

public class PersistenceTests : IDisposable
{
    readonly SqliteConnection sqlite = new("Data Source=:memory:");
    readonly DbContextOptions<Database> options;
    public PersistenceTests()
    {
        var builder = new DbContextOptionsBuilder<Database>();
        if (Environment.GetEnvironmentVariable("TEST_SQL") is string sql)
        {
            var cs = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(sql) { InitialCatalog = "StockFlowTest_" + Guid.NewGuid().ToString("N") };
            builder.UseSqlServer(cs.ToString(), s => s.MigrationsAssembly("StockFlow.API"));
        }
        else { sqlite.Open(); builder.UseSqlite(sqlite); }
        options = builder.Options;
        using var db = new Database(options);
        if (db.Database.IsSqlServer()) db.Database.Migrate(); else db.Database.EnsureCreated();
        var c = new Category { Name = "Audio" }; var s = new Supplier { Name = "Vendor" };
        db.AddRange(c, s); db.SaveChanges();
        db.Add(new Product { Sku = "ONE", CategoryId = c.Id, SupplierId = s.Id }); db.SaveChanges();
    }
    [Fact]
    public async Task DuplicateSku()
    {
        await using var db = new Database(options);
        db.Add(new Product { Sku = "ONE", CategoryId = 1, SupplierId = 1 });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
    [Fact]
    public async Task StaleWriteRollsBackMovement()
    {
        await using var a = new Database(options);
        await using var b = new Database(options);
        var p = await a.Set<Product>().SingleAsync();
        var stale = await b.Set<Product>().SingleAsync();
        a.Add(p.Change(3, "In", "", "", "a")); await a.SaveChangesAsync();
        b.Add(stale.Change(7, "In", "", "", "b"));
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => b.SaveChangesAsync());
        await using var fresh = new Database(options);
        Assert.Equal(3, (await fresh.Set<Product>().SingleAsync()).Stock);
        Assert.Single(await fresh.Set<Movement>().ToListAsync());
    }
    public void Dispose() { using var db = new Database(options); if (db.Database.IsSqlServer()) db.Database.EnsureDeleted(); sqlite.Dispose(); }
}

public class PostgresSchemaTests
{
    [Fact]
    public void DemoSchemaGeneratesWithoutSqlServerMigrations()
    {
        var options = new DbContextOptionsBuilder<Database>()
            .UseNpgsql("Host=localhost;Database=stockflow").Options;
        using var db = new Database(options);
        var script = db.Database.GenerateCreateScript();
        Assert.Contains("CREATE TABLE \"AspNetUsers\"", script);
        Assert.Contains("timestamp with time zone", script);
    }
}
