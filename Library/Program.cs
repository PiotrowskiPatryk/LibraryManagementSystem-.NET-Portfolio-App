using Library.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddAppDatabase(builder.Configuration, builder.Environment)
    .AddAppIdentityAndJwtAuth(builder.Configuration)
    .AddAppAuthorization()
    .AddAppApplicationServices()
    .AddAppMvcAndOpenApi(builder.Environment);

var app = builder.Build();

app.UseAppMigrations()
    .UseAppMiddlewares()
    .MapAppEndpoints();


app.Run();


// Make Program class accessible to integration tests
public partial class Program { }