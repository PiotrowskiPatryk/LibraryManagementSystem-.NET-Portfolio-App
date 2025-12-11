using Library.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;

namespace Library.Extensions;

public static class ApplicationBuilderExtensions
{
    public static WebApplication UseAppMigrations(this WebApplication app)
    {
        if (app.Environment.EnvironmentName != "Testing")
        {
            using var scope = app.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            dbContext.Database.Migrate();
        }

        return app;
    }

    public static WebApplication UseAppMiddlewares(this WebApplication app)
    {
        app.UseHttpsRedirection();
        app.UseStaticFiles();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();

        return app;
    }

    public static WebApplication MapAppEndpoints(this WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.UseSwagger();
            app.UseSwaggerUI(options =>
            {
                options.SwaggerEndpoint("/swagger/v1/swagger.json", "Library API v1");
                options.RoutePrefix = "swagger";
            });
        }

        app.MapControllers();
        app.MapRazorPages();

        return app;
    }
}