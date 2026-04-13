using DevTrack.API.Middlewares;
using DevTrack.Infrastructure.Security;
using DevTrack.Domain.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using System.IdentityModel.Tokens.Jwt;

public class UnitTests
{
    [Fact]
    public void T01_Credentials()
    {
        var jwt = new JwtProvider(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> {
            ["Jwt:Issuer"] = "local", ["Jwt:Audience"] = "tests", ["Jwt:ExpirationInMinutes"] = "60",
            ["Jwt:Secret"] = Guid.NewGuid().ToString("N")
        }).Build());
        var input = "東京" + Guid.NewGuid();
        var hash = jwt.HashPassword(input);
        Assert.NotEqual(hash, jwt.HashPassword(input));
        Assert.True(jwt.VerifyPassword(input, hash));
        Assert.False(jwt.VerifyPassword("wrong", hash));
        var user = new User { Id = 7, Email = "dev@example.test", Roles = [new Role { Name = "Developer" }] };
        JwtSecurityToken Issue() => new JwtSecurityTokenHandler().ReadJwtToken(jwt.GenerateToken(user));
        var token = Issue();
        Assert.NotEqual(token.Id, Issue().Id);
        Assert.Equal("7", token.Subject);
        Assert.Contains(token.Claims, c => c.Value == user.Email);
        Assert.Contains(token.Claims, c => c.Value == "Developer");
        Assert.Contains(token.Claims, c => c.Value == user.SessionId.ToString());
        Assert.InRange(token.ValidTo, DateTime.UtcNow.AddMinutes(59), DateTime.UtcNow.AddMinutes(61));
    }

    [Fact]
    public void T02_StatusMatrix()
    {
        foreach (var from in Enum.GetValues<BugStatus>())
        foreach (var to in Enum.GetValues<BugStatus>())
        {
            var bug = new Bug { Status = from, AssignedToId = 1 };
            bool allowed = ((int)from, (int)to) is (0,1) or (1,2) or (2,3) or (2,0) or (3,0);
            Assert.Equal(allowed, bug.CanTransition(to));
            bug.AssignedToId = null;
            Assert.False(bug.CanTransition(to));
        }
    }

    [Fact]
    public async Task T03_InternalErrors()
    {
        foreach (var ex in new Exception[] { new TimeoutException("sensitive"), new Exception("sensitive") })
        {
            var middleware = new ExceptionMiddleware(_ => throw ex, NullLogger<ExceptionMiddleware>.Instance);
            var context = new DefaultHttpContext();
            context.Response.Body = new MemoryStream();
            await middleware.InvokeAsync(context);
            Assert.Equal(ex is TimeoutException ? 503 : 500, context.Response.StatusCode);
            context.Response.Body.Position = 0;
            var json = await new StreamReader(context.Response.Body).ReadToEndAsync();
            Assert.Contains("error", json);
            Assert.DoesNotContain("sensitive", json);
        }
    }
}
