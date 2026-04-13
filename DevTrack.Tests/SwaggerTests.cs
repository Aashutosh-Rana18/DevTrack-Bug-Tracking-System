using Microsoft.Playwright;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Text;

public partial class ApiTests
{
    [Fact]
    public async Task T08_AccessContract()
    {
        var doc = await Call(client, "GET", "/swagger/v1/swagger.json", 200);
        var expected = new Dictionary<string,string>
        {
            ["/api/auth/register"]="post", ["/api/auth/login"]="post", ["/api/auth/me"]="get",
            ["/api/auth/logout"]="post", ["/api/users"]="get", ["/api/users/{id}/role"]="put",
            ["/api/projects"]="get post", ["/api/projects/{id}"]="delete get put",
            ["/api/bugs"]="get post", ["/api/bugs/{id}"]="delete get put",
            ["/api/bugs/{id}/assign"]="patch", ["/api/bugs/{id}/status"]="patch",
            ["/api/bugs/{id}/activity"]="get", ["/api/notifications"]="get",
            ["/api/bugs/{id}/comments"]="get post", ["/api/bugs/{id}/comments/{commentid}"]="delete put"
        };
        var paths = doc.GetProperty("paths").EnumerateObject().ToDictionary(x => x.Name.ToLowerInvariant(), x => x.Value);
        Assert.Equal(expected.Keys.Order(), paths.Keys.Order());
        foreach (var (path,verbs) in expected)
        {
            Assert.Equal(verbs, string.Join(" ", paths[path].EnumerateObject().Select(p => p.Name).Order()));
            foreach (var method in paths[path].EnumerateObject())
            {
                var anonymous = path is "/api/auth/login" or "/api/auth/register";
                Assert.Equal(!anonymous, method.Value.TryGetProperty("security", out var security) && security.GetArrayLength() > 0);
                if (!anonymous) await Call(client, method.Name, path.Replace("{id}", "1").Replace("{commentid}", "1"), 401);
            }
        }
        await Call(client, "GET", "/api/bug", 401);
        client.DefaultRequestHeaders.Authorization = new("Bearer", "malformed");
        await Call(client, "GET", "/api/projects", 401);
        var valid = new JwtSecurityTokenHandler().ReadJwtToken((await Login()).DefaultRequestHeaders.Authorization!.Parameter);
        var expired = new JwtSecurityToken(valid.Issuer, valid.Audiences.Single(),
            valid.Claims.Where(x => x.Type is not ("exp" or "nbf" or "iat")), DateTime.UtcNow.AddMinutes(-5),
            DateTime.UtcNow.AddSeconds(-1), new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(host.Key)),
            SecurityAlgorithms.HmacSha256));
        client.DefaultRequestHeaders.Authorization = new("Bearer", new JwtSecurityTokenHandler().WriteToken(expired));
        await Call(client, "GET", "/api/projects", 401);
    }

    private static async Task<IBrowser> Browser(IPlaywright engine) =>
        await engine.Chromium.LaunchAsync(new() { Channel = Environment.GetEnvironmentVariable("BROWSER_CHANNEL") });

    [Fact]
    public async Task T22_SwaggerDesktop()
    {
        using var engine = await Playwright.CreateAsync();
        await using var browser = await Browser(engine);
        var page = await browser.NewPageAsync();
        var errors = new List<string>();
        page.PageError += (_, message) => errors.Add(message);
        page.Console += (_, m) => { if (m.Type == "error" && !m.Text.Contains("400")) errors.Add(m.Text); };
        await page.GotoAsync(new Uri(client.BaseAddress!, "/swagger").AbsoluteUri);
        var login = page.Locator(".opblock").Filter(new() { HasText = "/api/Auth/login" });
        await login.Locator(".opblock-summary").ClickAsync();
        await login.Locator(".try-out__btn").ClickAsync();
        var editor = login.Locator("textarea").First;
        await editor.FillAsync("{}");
        await login.Locator(".execute").ClickAsync();
        await Assertions.Expect(login.Locator(".live-responses-table tbody .response-col_status")).ToContainTextAsync("400");
        await editor.FillAsync(JsonSerializer.Serialize(new { email = TestHost.Admin, password = host.Password }));
        await login.Locator(".execute").ClickAsync();
        await Assertions.Expect(login.Locator(".live-responses-table tbody .response-col_status")).ToContainTextAsync("200");
        var token = JsonDocument.Parse(await login.Locator(".live-responses-table .highlight-code pre").First.InnerTextAsync())
            .RootElement.GetProperty("accessToken").GetString()!;
        await page.Locator(".auth-wrapper .authorize").ClickAsync();
        await page.Locator(".auth-container input").FillAsync(token);
        await page.Locator(".modal-ux .authorize").ClickAsync();
        await page.Locator(".auth-btn-wrapper .btn-done").ClickAsync();
        var me = page.Locator(".opblock").Filter(new() { HasText = "/api/Auth/me" });
        await me.Locator(".opblock-summary").ClickAsync();
        await me.Locator(".try-out__btn").ClickAsync();
        await me.Locator(".execute").ClickAsync();
        await Assertions.Expect(me.Locator(".live-responses-table tbody .response-col_status")).ToContainTextAsync("200");
        await page.Locator(".auth-wrapper .authorize").ClickAsync();
        await page.Locator(".modal-ux").GetByText("Logout", new() { Exact = true }).ClickAsync();
        await Assertions.Expect(page.Locator(".auth-container input")).ToBeVisibleAsync();
        await page.ReloadAsync();
        await page.Locator(".opblock").First.WaitForAsync();
        Assert.Empty(errors);
    }

    [Fact]
    public async Task T23_MobileAndOffline()
    {
        using var engine = await Playwright.CreateAsync();
        await using var browser = await Browser(engine);
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 375, Height = 812 } });
        var errors = new List<string>();
        page.PageError += (_, message) => errors.Add(message);
        var url = new Uri(client.BaseAddress!, "/swagger").AbsoluteUri;
        await page.GotoAsync(url);
        var first = page.Locator(".opblock").First;
        await first.Locator(".opblock-summary").ClickAsync();
        await Assertions.Expect(first.Locator(".try-out__btn")).ToBeVisibleAsync();
        await first.Locator(".opblock-summary").ClickAsync();
        await Assertions.Expect(first.Locator(".try-out__btn")).ToBeHiddenAsync();
        await page.Context.SetOfflineAsync(true);
        await Assert.ThrowsAsync<PlaywrightException>(() => page.GotoAsync(url + "/index.html?offline=true"));
        await page.Context.SetOfflineAsync(false);
        await page.GotoAsync(url);
        await first.WaitForAsync();
        var operations = page.Locator(".opblock");
        await Assertions.Expect(operations).ToHaveCountAsync(24);
        foreach (var operation in await operations.AllAsync())
        {
            await operation.Locator(".opblock-summary").ClickAsync();
            var button = operation.Locator(".try-out__btn");
            await button.ClickAsync();
            await Assertions.Expect(operation.Locator(".execute")).ToBeVisibleAsync();
            await button.ClickAsync();
            await Assertions.Expect(operation.Locator(".execute")).ToBeHiddenAsync();
            await operation.Locator(".opblock-summary").ClickAsync();
        }
        Assert.Empty(errors);
    }
}
