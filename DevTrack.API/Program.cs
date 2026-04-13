using System.Text;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using DevTrack.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using DevTrack.API.Middlewares;
using DevTrack.Application.Interfaces;
using DevTrack.Application.Services;
using Serilog;
using DevTrack.Infrastructure.Repositories;
using DevTrack.Infrastructure.Security;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSerilog(log => log.MinimumLevel.Warning().WriteTo.Console());
builder.Services.AddDbContext<DevTrackDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IBugRepository, BugRepository>();
builder.Services.AddScoped<IProjectRepository, ProjectRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IBugService, BugService>();
builder.Services.AddSingleton<IJwtProvider, JwtProvider>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Swagger Auth Support
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "DevTrack API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Description = "Paste the accessToken value.",
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer"
    });
    c.OperationFilter<AuthorizationDocumentation>();
});

// Setup JWT Authentication
var jwtSettings = builder.Configuration.GetSection("Jwt");
if (string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("DefaultConnection")))
    throw new InvalidOperationException("Configure ConnectionStrings__DefaultConnection.");
if (string.IsNullOrWhiteSpace(jwtSettings["Secret"]) || Encoding.UTF8.GetByteCount(jwtSettings["Secret"]!) < 32)
    throw new InvalidOperationException("Jwt__Secret requires at least 32 UTF-8 bytes.");
if (!int.TryParse(jwtSettings["ExpirationInMinutes"], out var ttl) || ttl is < 1 or > 1440)
    throw new InvalidOperationException("Jwt__ExpirationInMinutes must be between 1 and 1440.");
if (string.IsNullOrWhiteSpace(jwtSettings["Issuer"]) || string.IsNullOrWhiteSpace(jwtSettings["Audience"]))
    throw new InvalidOperationException("Configure JWT issuer and audience.");
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidAudience = jwtSettings["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["Secret"]!))
    };
    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var db = context.HttpContext.RequestServices.GetRequiredService<DevTrackDbContext>();
            var principal = context.Principal!;
            if (!int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ||
                !Guid.TryParse(principal.FindFirstValue("session"), out var session) ||
                !await db.Users.AnyAsync(u => u.Id == id && u.SessionId == session, context.HttpContext.RequestAborted))
                context.Fail("Session ended.");
        }
    };
});

var app = builder.Build();

app.UseMiddleware<ExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<DevTrackDbContext>();
    await SeedData.InitializeAsync(db, app.Configuration);
}
// Preserve the original singular path without duplicating OpenAPI operations.
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api/bug", out var tail))
        context.Request.Path = "/api/bugs" + tail;
    await next();
});
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program { }
