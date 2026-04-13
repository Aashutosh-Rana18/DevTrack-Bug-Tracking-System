global using System.Diagnostics;
global using DevTrack.Domain.Entities;
using Microsoft.Data.SqlClient;

public partial class ApiTests(TestHost host) : IClassFixture<TestHost>
{
    private readonly HttpClient client = host.CreateClient();
    private static string Email() => $"{Guid.NewGuid():N}@example.test";
    private object Signup(string email) => new { email, password = host.Password, name = "अजय O'Neil", role = "Admin" };
    private static int Id(JsonElement json) => json.GetProperty("id").GetInt32();

    private static async Task<JsonElement> Call(HttpClient c, string method, string url, int expected, object? body = null)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (body != null) request.Content = JsonContent.Create(body);
        using var response = await c.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True((int)response.StatusCode == expected,
            $"{method} {url} expected {expected}, received {(int)response.StatusCode}");
        if (text.Length == 0) return default;
        Assert.Contains("json", response.Content.Headers.ContentType!.MediaType);
        using var json = JsonDocument.Parse(text);
        return json.RootElement.Clone();
    }


    private async Task<HttpClient> Login(string email = TestHost.Admin)
    {
        var c = host.CreateClient();
        var result = await Call(c, "POST", "/api/auth/login", 200, new { email, password = host.Password });
        Assert.Equal(result.GetProperty("token").GetString(), result.GetProperty("accessToken").GetString());
        c.DefaultRequestHeaders.Authorization = new("Bearer", result.GetProperty("accessToken").GetString());
        return c;
    }

    private async Task<(HttpClient Client, int Id)> Member(string role = "Developer")
    {
        var email = Email();
        var result = await Call(client, "POST", "/api/auth/register", 201, Signup(email));
        var id = result.GetProperty("userId").GetInt32();
        if (role != "Developer") await Call(await Login(), "PUT", $"/api/users/{id}/role", 204, new { role });
        return (await Login(email), id);
    }

    private async Task<int> Project() => Id(await Call(await Login(), "POST", "/api/projects", 201,
        new { name = Guid.NewGuid().ToString() }));

    private static async Task<int> Report(HttpClient c, int projectId) =>
        Id(await Call(c, "POST", "/api/bugs", 201, new { title = "Unexpected result", projectId }));

    private static Task<JsonElement> Status(HttpClient c, int bug, int status, int code = 200) =>
        Call(c, "PATCH", $"/api/bugs/{bug}/status", code, new { status });

    private async Task StartupError(string sql, string key, string minutes, string expected, bool badSeed = false)
    {
        using var temp = new TemporaryDirectory();
        var info = new ProcessStartInfo("dotnet") {
            WorkingDirectory = temp.Path, RedirectStandardError = true, RedirectStandardOutput = true,
            UseShellExecute = false, CreateNoWindow = true
        };
        if (badSeed) info.Environment["Bootstrap__Password"] = "tiny";
        info.ArgumentList.Add(typeof(Program).Assembly.Location);
        info.Environment["ConnectionStrings__DefaultConnection"] = sql;
        info.Environment["Jwt__Secret"] = key;
        info.Environment["Jwt__Issuer"] = "qa";
        info.Environment["Jwt__Audience"] = "qa";
        info.Environment["Jwt__ExpirationInMinutes"] = minutes;
        using var proc = Process.Start(info)!;
        var errors = proc.StandardError.ReadToEndAsync();
        var output = proc.StandardOutput.ReadToEndAsync();
        try { await proc.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(20)); }
        finally { if (!proc.HasExited) proc.Kill(true); }
        Assert.NotEqual(0, proc.ExitCode);
        var logs = await errors + await output;
        Assert.Contains(expected, logs, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(host.Key, logs);
        Assert.DoesNotContain(host.Password, logs);
    }

    private sealed class TemporaryDirectory : IDisposable
    {
        public string Path { get; } = Directory.CreateTempSubdirectory().FullName;
        public void Dispose() => Directory.Delete(Path, true);
    }


    [Fact]
    public async Task T04_Configuration()
    {
        await StartupError("", host.Key, "60", "DefaultConnection");
        await StartupError(host.Connection, "tiny", "60", "Secret");
        await StartupError(host.Connection, host.Key, "0", "ExpirationInMinutes");
        await StartupError(host.Connection, host.Key, "60", "bootstrap", true);
    }

    [Fact]
    public async Task T05_Schema()
    {
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DevTrackDbContext>();
        await SeedData.InitializeAsync(db, scope.ServiceProvider.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>());
        Assert.Single(await db.Database.GetAppliedMigrationsAsync());
        Assert.Equal(new[] { "Admin", "Developer", "Tester" }, await db.Roles.OrderBy(x => x.Name).Select(x => x.Name).ToArrayAsync());
        Assert.Single(await db.Users.Where(x => x.Email == TestHost.Admin).ToListAsync());
        var noSeed = new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build();
        await SeedData.InitializeAsync(db, noSeed);
        await Call(await Login(), "GET", "/api/users", 200);
        db.Users.Add(new User { Email = TestHost.Admin });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        db.ChangeTracker.Clear();
        db.Bugs.Add(new Bug { CreatedById = await db.Users.Select(u => u.Id).FirstAsync(), ProjectId = int.MaxValue });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task T06_Sessions()
    {
        var email = Email();
        var result = await Call(client, "POST", "/api/auth/register", 201, Signup(email.ToUpperInvariant()));
        var first = host.CreateClient();
        first.DefaultRequestHeaders.Authorization = new("Bearer", result.GetProperty("accessToken").GetString());
        var me = await Call(first, "GET", "/api/auth/me", 200);
        Assert.Equal(email, me.GetProperty("email").GetString());
        Assert.Equal("अजय O'Neil", me.GetProperty("name").GetString());
        Assert.Equal("Developer", me.GetProperty("role").GetString());
        Assert.DoesNotContain("password", me.ToString(), StringComparison.OrdinalIgnoreCase);
        var c = await Login(email);
        await Call(c, "POST", "/api/auth/logout", 204);
        await Call(first, "GET", "/api/auth/me", 401);
        await Call(c, "GET", "/api/auth/me", 401);
    }

    [Fact]
    public async Task T07_BadInputs()
    {
        var email = Email();
        const string route = "/api/auth/register";
        await Call(client, "POST", route, 201, Signup(email));
        await Call(client, "POST", route, 409, Signup(email.ToUpperInvariant()));
        await Call(client, "POST", "/api/auth/login", 401, new { email, password = Guid.NewGuid().ToString() });
        await Call(client, "POST", "/api/auth/login", 401, Signup(Email()));
        foreach (var body in new object[] { new {}, Signup(""), Signup("broken"), new { email = 1 },
            new { email, password = (string?)null, name = "A" }, new { email, password = new string('界',25), name = "A" },
            new { email, password = "short", name = "A" }, new { email, password = host.Password, name = " " } })
            await Call(client, "POST", route, 400, body);
        await Call(client, "POST", "/api/auth/login", 400, new { email, password = "" });
    }

    [Fact]
    public async Task T09_AdminRoles()
    {
        var admin = await Login();
        var email = Email();
        var id = (await Call(client, "POST", "/api/auth/register", 201, Signup(email))).GetProperty("userId").GetInt32();
        var user = await Login(email);
        var path = $"/api/users/{id}/role";
        var tester = new { role = "Tester" };
        await Call(user, "GET", "/api/users", 403);
        await Call(user, "PUT", path, 403, tester);
        var list = await Call(admin, "GET", "/api/users", 200);
        Assert.DoesNotContain("password", list.ToString(), StringComparison.OrdinalIgnoreCase);
        var self = Id(await Call(admin, "GET", "/api/auth/me", 200));
        await Call(admin, "PUT", $"/api/users/{self}/role", 400, tester);
        await Call(admin, "PUT", "/api/users/2147483647/role", 404, tester);
        await Call(admin, "PUT", path, 400, new { role = "Root" });
        await Call(admin, "PUT", path, 204, tester);
        await Call(user, "GET", "/api/auth/me", 401);
        Assert.Equal("Tester", (await Call(await Login(email), "GET", "/api/auth/me", 200)).GetProperty("role").GetString());
    }

    [Fact]
    public async Task T21_OfflineSql()
    {
        await StartupError("Server=127.0.0.1,1;Database=Offline;Integrated Security=true;Connect Timeout=1;ConnectRetryCount=0",
            host.Key, "60", "SqlException");
    }
}
