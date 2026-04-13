global using Xunit;
global using System.Net.Http.Json;
global using System.Text.Json;
global using Microsoft.EntityFrameworkCore;
global using Microsoft.Extensions.DependencyInjection;
global using DevTrack.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;

public sealed class TestHost : WebApplicationFactory<Program>
{
    public string Key { get; } = Guid.NewGuid().ToString("N");
    public string Password { get; } = Guid.NewGuid().ToString("N");
    public const string Admin = "admin@example.test";
    public string Connection { get; }

    public TestHost()
    {
        var sql = new SqlConnectionStringBuilder {
            DataSource = "127.0.0.1,14349", InitialCatalog = "DevTrackQA_" + Guid.NewGuid().ToString("N"),
            UserID = "sa", TrustServerCertificate = true, ConnectTimeout = 5,
            Password = Environment.GetEnvironmentVariable("TEST_SQL_PASSWORD")
                ?? throw new InvalidOperationException("Start the disposable SQL container and set TEST_SQL_PASSWORD.")
        };
        Connection = sql.ConnectionString;
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", Connection);
        Environment.SetEnvironmentVariable("Jwt__Secret", Key);
        Environment.SetEnvironmentVariable("Bootstrap__Email", Admin);
        Environment.SetEnvironmentVariable("Bootstrap__Password", Password);
        UseKestrel(0);
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await using var db = new DevTrackDbContext(
            new DbContextOptionsBuilder<DevTrackDbContext>().UseSqlServer(Connection).Options);
        await db.Database.EnsureDeletedAsync();
    }
}
