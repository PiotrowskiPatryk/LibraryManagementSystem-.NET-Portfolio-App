using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Library.Data;
using Library.Models.Configuration;
using Library.Tests.Helpers;

namespace Library.Tests.Integration.TestFixtures;

/// <summary>
/// WebApplicationFactory for integration testing.
/// Uses isolated InMemory database per factory instance for test isolation.
/// For PostgreSQL-specific tests, use DatabaseFixture directly.
/// </summary>
public class LibraryWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"LibraryTestDatabase_{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            services.AddDbContext<ApplicationDbContext>(options =>
            {
                options.UseInMemoryDatabase(_databaseName);
            });

            services.Configure<JwtSettings>(options =>
            {
                options.SecretKey = JwtTestSettings.SecretKey;
                options.Issuer = JwtTestSettings.Issuer;
                options.Audience = JwtTestSettings.Audience;
                options.ExpirationMinutes = JwtTestSettings.ExpirationMinutes;
            });

            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = JwtTestSettings.Issuer,
                    ValidAudience = JwtTestSettings.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtTestSettings.SecretKey)),
                    ClockSkew = TimeSpan.Zero
                };
            });
        });
    }

    /// <summary>
    /// Seeds the database with initial test data.
    /// Call this method if your test needs pre-populated data.
    /// </summary>
    public async Task SeedDataAsync()
    {
        var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await DatabaseSeeder.SeedAsync(dbContext);
    }
}
