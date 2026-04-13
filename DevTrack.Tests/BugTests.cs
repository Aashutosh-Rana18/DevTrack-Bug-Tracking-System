public partial class ApiTests
{
    [Fact]
    public async Task T10_ProjectCrud()
    {
        var admin = await Login();
        var c = (await Member()).Client;
        var input = new { name = "टीम " + Guid.NewGuid(), description = "Dev" };
        const string path = "/api/projects";
        await Call(c, "POST", path, 403, input);
        using var created = await admin.PostAsJsonAsync(path, input);
        Assert.Equal(201, (int)created.StatusCode);
        var id = Id(await created.Content.ReadFromJsonAsync<JsonElement>());
        var url = $"{path}/{id}";
        Assert.EndsWith(url, created.Headers.Location!.ToString());
        Assert.Equal(input.name, (await Call(c, "GET", url, 200)).GetProperty("name").GetString());
        Assert.Contains((await Call(c, "GET", path, 200)).EnumerateArray(), x => Id(x) == id);
        await Call(admin, "POST", path, 409, input);
        await Call(admin, "GET", "/api/projects/2147483647", 404);
        await Call(admin, "PUT", "/api/projects/2147483647", 404, input);
        await Call(admin, "DELETE", "/api/projects/2147483647", 404);
        foreach (var name in new[] { " ", new string('a',151) })
            await Call(admin, "PUT", url, 400, new { name });
        await Call(admin, "PUT", url, 204, new { name = "Updated" });
        Assert.Equal("Updated", (await Call(c, "GET", url, 200)).GetProperty("name").GetString());
        await Call(c, "DELETE", url, 403);
        await Call(admin, "DELETE", url, 204);
        await Call(c, "GET", url, 404);
    }

    [Fact]
    public async Task T11_FullWorkflow()
    {
        var admin = await Login();
        var (tester, reporter) = await Member("Tester");
        var (dev, assignee) = await Member();
        var project = await Project();
        var id = await Report(tester, project);
        var path = $"/api/bugs/{id}";
        await Call(admin, "DELETE", $"/api/projects/{project}", 409);
        var bug = await Call(admin, "PATCH", path + "/assign", 200, assignee);
        Assert.Equal("Open", bug.GetProperty("status").GetString());
        Assert.Equal("Medium", bug.GetProperty("priority").GetString());
        Assert.Equal(assignee, bug.GetProperty("assignedToId").GetInt32());
        var inbox = await Call(dev, "GET", "/api/notifications", 200);
        Assert.Equal(id, inbox.EnumerateArray().Single().GetProperty("bugId").GetInt32());
        Assert.Equal("InProgress", (await Status(dev, id, 1)).GetProperty("status").GetString());
        Assert.Equal("Resolved", (await Status(dev, id, 2)).GetProperty("status").GetString());
        Assert.Equal("Closed", (await Status(tester, id, 3)).GetProperty("status").GetString());
        await Call(admin, "PATCH", path + "/assign", 409, (await Member()).Id);
        Assert.Equal("Open", (await Status(tester, id, 0)).GetProperty("status").GetString());
        var log = (await Call(tester, "GET", path + "/activity", 200)).EnumerateArray().ToList();
        Assert.Equal(6, log.Count);
        Assert.Equal(reporter, log[0].GetProperty("userId").GetInt32());
        Assert.Equal(assignee, log[2].GetProperty("userId").GetInt32());
        Assert.All(log, row => Assert.Equal(id, row.GetProperty("entityId").GetInt32()));
        await Call(admin, "DELETE", path, 204);
        await Call(dev, "GET", path, 404);
        await Call(admin, "DELETE", $"/api/projects/{project}", 204);
    }

    [Fact]
    public async Task T12_CrudAndLegacy()
    {
        var c = (await Member("Tester")).Client;
        var projectId = await Project();
        var title = new string('z', 180);
        var response = await Call(c, "POST", "/api/Bug", 201, new { title, projectId, priority = 3 });
        var id = Id(response);
        Assert.Equal("Critical", response.GetProperty("priority").GetString());
        Assert.Equal(title, (await Call(c, "GET", $"/api/Bug/{id}", 200)).GetProperty("title").GetString());
        Assert.Single((await Call(c, "GET", "/api/Bug", 200)).EnumerateArray());
        await Call(c, "PUT", $"/api/bugs/{id}", 200, new { title = "Edited", description = "Updated", priority = 0 });
        var bug = (await Call(c, "GET", "/api/bugs", 200)).EnumerateArray().Single();
        Assert.Equal("Updated", bug.GetProperty("description").GetString());
        Assert.Equal("Low", bug.GetProperty("priority").GetString());
        var (dev, user) = await Member();
        await Call(await Login(), "PATCH", $"/api/Bug/{id}/assign", 200, user);
        await Call(dev, "PATCH", $"/api/Bug/{id}/status", 200, new { status = 1 });
        await Call(await Login(), "DELETE", $"/api/bugs/{id}", 204);
        await Call(c, "GET", $"/api/Bug/{id}", 404);
    }

    [Fact]
    public async Task T13_ReportValidation()
    {
        var c = (await Member("Tester")).Client;
        var projectId = await Project();
        int id = await Report(c, projectId);
        foreach (var body in new object[] { new { projectId, title = "" }, new { projectId, title = (string?)null },
            new { projectId, title = new string('x', 181) }, new { projectId, title = 42 },
            new { projectId, title = "a", priority = 4 }, new { projectId, title = "a", description = new string('x',4001) } })
        {
            await Call(c, "POST", "/api/bugs", 400, body);
            await Call(c, "PUT", $"/api/bugs/{id}", 400, body);
        }
        await Call(c, "POST", "/api/bugs", 404, new { title = "a", projectId = int.MaxValue });
        await Call(c, "POST", "/api/bugs", 400, new { title = "a" });
        Assert.Single((await Call(c, "GET", "/api/bugs", 200)).EnumerateArray());
    }

    [Fact]
    public async Task T14_Isolation()
    {
        var c = (await Member("Tester")).Client;
        var stranger = (await Member("Tester")).Client;
        var (dev, user) = await Member();
        var project = await Project();
        var id = await Report(c, project);
        var path = $"/api/bugs/{id}";
        await Call(dev, "POST", "/api/bugs", 403, new { title = "x", projectId = project });
        foreach (var other in new[] { stranger, dev })
        {
            Assert.Empty((await Call(other, "GET", "/api/bugs", 200)).EnumerateArray());
            await Call(other, "GET", path, 404);
            await Call(other, "GET", path + "/activity", 404);
            await Call(other, "PATCH", path + "/assign", 403, user);
            await Call(other, "DELETE", path, 403);
            await Call(other, "PATCH", path + "/status", 404, new { status = 1 });
        }
        await Call(stranger, "PUT", path, 404, new { title = "new" });
        await Call(await Login(), "PATCH", path + "/assign", 200, user);
        Assert.Empty((await Call((await Member()).Client, "GET", "/api/notifications", 200)).EnumerateArray());
        Assert.Single((await Call(dev, "GET", "/api/bugs", 200)).EnumerateArray());
    }

    [Fact]
    public async Task T15_Assignment()
    {
        var admin = await Login();
        var (tester, reporter) = await Member("Tester");
        var (dev, user) = await Member();
        var id = await Report(tester, await Project());
        var path = $"/api/bugs/{id}/assign";
        await Call(admin, "PATCH", path, 404, int.MaxValue);
        await Call(admin, "PATCH", path, 400, reporter);
        await Call(admin, "PATCH", path, 400, 0);
        await Call(admin, "PATCH", "/api/bugs/2147483647/assign", 404, user);
        await Call(admin, "PATCH", path, 200, user);
        await Call(admin, "PATCH", path, 409, user);
        await Call(admin, "PUT", $"/api/users/{user}/role", 409, new { role = "Tester" });
        await Call(dev, "PUT", $"/api/bugs/{id}", 403, new { title = "Reporter only" });
        await Call(admin, "PATCH", path, 200, (await Member()).Id);
        await Call(dev, "GET", $"/api/bugs/{id}", 404);
        Assert.Empty((await Call(dev, "GET", "/api/notifications", 200)).EnumerateArray());
    }

    [Fact]
    public async Task T16_StatusRules()
    {
        var tester = (await Member("Tester")).Client;
        var (dev, user) = await Member();
        var id = await Report(tester, await Project());
        var path = $"/api/bugs/{id}";
        await Call(await Login(), "PATCH", path + "/assign", 200, user);
        await Status(tester, id, 1, 403);
        await Status(dev, id, 2, 409);
        await Status(dev, id, 99, 400);
        await Status(dev, id, 3, 403);
        await Call(dev, "PATCH", path + "/status", 400, new {});
        Assert.Equal("Open", (await Call(dev, "GET", path, 200)).GetProperty("status").GetString());
        Assert.Equal(2, (await Call(dev, "GET", path + "/activity", 200)).GetArrayLength());
    }

    [Fact]
    public async Task T17_Comments()
    {
        var tester = (await Member("Tester")).Client;
        var (dev, user) = await Member();
        var id = await Report(tester, await Project());
        var path = $"/api/bugs/{id}/comments";
        var body = new { text = "टिप्पणी" };
        await Call(dev, "GET", path, 404);
        await Call(dev, "POST", path, 404, body);
        await Call(await Login(), "PATCH", $"/api/bugs/{id}/assign", 200, user);
        var url = path + "/" + Id(await Call(dev, "POST", path, 201, body));
        Assert.Equal(body.text, (await Call(tester, "GET", path, 200)).EnumerateArray().Single().GetProperty("text").GetString());
        await Call(tester, "PUT", url, 404, body);
        await Call(tester, "DELETE", url, 404);
        foreach (var text in new[] { null, "", " ", new string('x', 2001) })
            await Call(dev, "POST", path, 400, new { text });
        await Call(dev, "PUT", url, 204, new { text = "Edited" });
        Assert.Contains("Edited", (await Call(tester, "GET", path, 200)).ToString());
        await Call(dev, "DELETE", url, 204);
        await Call(dev, "DELETE", url, 404);
        Assert.Empty((await Call(dev, "GET", path, 200)).EnumerateArray());
    }

    [Fact]
    public async Task T18_LiteralRoundTrip()
    {
        var c = (await Member("Tester")).Client;
        var title = "O'Neil; -- <b>text</b> ../notes $(name) & 東京";
        await Call(c, "POST", "/api/bugs", 201, new { title, projectId = await Project() });
        var row = (await Call(c, "GET", "/api/bugs", 200)).EnumerateArray().Single();
        Assert.Equal(title, row.GetProperty("title").GetString());
    }

    [Fact]
    public async Task T19_Races()
    {
        var email = Email();
        var responses = await Task.WhenAll(new[] { email, email.ToUpperInvariant() }
            .Select(x => client.PostAsJsonAsync("/api/auth/register", Signup(x))));
        Assert.Equal(new[] {201,409}, responses.Select(x => (int)x.StatusCode).Order().ToArray());
        var id = await Report((await Member("Tester")).Client, await Project());
        var options = new DbContextOptionsBuilder<DevTrackDbContext>().UseSqlServer(host.Connection).Options;
        await using var a = new DevTrackDbContext(options);
        await using var b = new DevTrackDbContext(options);
        (await a.Bugs.FindAsync(id))!.Title = "A";
        (await b.Bugs.FindAsync(id))!.Title = "B";
        await a.SaveChangesAsync();
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => b.SaveChangesAsync());
    }

    [Fact]
    public async Task T20_Performance()
    {
        var c = (await Member("Tester")).Client;
        await Report(c, await Project());
        var watch = Stopwatch.StartNew();
        var pages = await Task.WhenAll(Enumerable.Range(0,20).Select(_ => Call(c, "GET", "/api/bugs", 200)));
        Assert.All(pages, p => Assert.Single(p.EnumerateArray()));
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10));
    }
}
